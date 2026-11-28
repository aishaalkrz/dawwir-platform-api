using System.Globalization;
using System.Text.RegularExpressions;

namespace PlatformJobsApi.Services.Files;

public sealed partial class ProfileFileStore
{
    public static Task BlockLegacyStaticAccess(HttpContext context, RequestDelegate next)
    {
        var path = context.Request.Path.Value?.Replace('\\', '/');
        if (path != null && (path.Equals("/uploads/resumes", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/uploads/resumes/", StringComparison.OrdinalIgnoreCase)))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }
        return next(context);
    }
    private readonly string _privateRoot;
    private readonly string _photoRoot;
    public ProfileFileStore(IWebHostEnvironment env, IConfiguration configuration)
    {
        var webroot = Path.GetFullPath(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"));
        _privateRoot = Path.GetFullPath(configuration["ProfileFiles:PrivateRoot"] ?? Path.Combine(env.ContentRootPath, "App_Data", "resumes"));
        _photoRoot = Path.GetFullPath(configuration["ProfileFiles:PhotoRoot"] ?? Path.Combine(webroot, "uploads", "profiles"));
        if (Within(webroot, _privateRoot) || _privateRoot == webroot) throw new InvalidOperationException("Private resume storage must be outside webroot.");
    }

    [GeneratedRegex(@"^/api/resumes/([1-9][0-9]*)/([a-f0-9]{32})\.(pdf|docx)$", RegexOptions.CultureInvariant)]
    private static partial Regex ReferencePattern();

    public static bool TryParse(string? reference, out int ownerId, out string fileName)
    {
        ownerId = 0; fileName = "";
        if (reference == null) return false;
        var match = ReferencePattern().Match(reference);
        if (!match.Success || match.Value.Length != reference.Length || !int.TryParse(match.Groups[1].Value, out ownerId)) return false;
        fileName = match.Groups[2].Value + "." + match.Groups[3].Value;
        return true;
    }

    public bool Owns(int userId, string? reference) => TryParse(reference, out var owner, out _) && owner == userId;

    public string Resolve(int ownerId, string reference)
    {
        if (!TryParse(reference, out var owner, out var file) || owner != ownerId) throw new ArgumentException("Invalid or unowned resume identifier.");
        return Contained(_privateRoot, ownerId.ToString(CultureInfo.InvariantCulture), file);
    }

    public bool Exists(int ownerId, string reference) => File.Exists(Resolve(ownerId, reference));

    public async Task<string> SaveResumeAsync(int userId, IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var bytes = await FileContentValidator.ReadAsync(file, FileContentValidator.ResumeLimit);
        var validated = FileContentValidator.Resume(bytes, extension);
        var reference = $"/api/resumes/{userId}/{Guid.NewGuid():N}{extension}";
        var path = Resolve(userId, reference);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await output.WriteAsync(validated);
        return reference;
    }

    public async Task<string> SavePhotoAsync(int userId, IFormFile file)
    {
        var bytes = await FileContentValidator.ReadAsync(file, FileContentValidator.ImageLimit);
        var validated = FileContentValidator.Image(bytes, Path.GetExtension(file.FileName));
        var name = $"{Guid.NewGuid():N}.png";
        var path = Contained(_photoRoot, userId.ToString(CultureInfo.InvariantCulture), name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await output.WriteAsync(validated);
        return $"/uploads/profiles/{userId}/{name}";
    }

    // No old-file deletion: legacy paths are untrusted and existing uploads must be preserved.
    private static bool Within(string root, string path) => path.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    private static string Contained(string root, string owner, string file)
    {
        var target = Path.GetFullPath(Path.Combine(root, owner, file));
        if (!Within(root, target)) throw new ArgumentException("Invalid file location.");
        // Do not traverse symlinks/junctions, including at or above the configured storage root.
        for (var current = new DirectoryInfo(Path.GetDirectoryName(target)!); current != null; current = current.Parent)
            if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new ArgumentException("Linked upload directories are not allowed.");
        if (File.Exists(target) && (File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0)
            throw new ArgumentException("Linked upload files are not allowed.");
        return target;
    }
}
