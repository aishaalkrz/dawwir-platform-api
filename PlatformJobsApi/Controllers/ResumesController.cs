using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Files;

namespace PlatformJobsApi.Controllers;

[ApiController]
[Authorize]
[Route("api/resumes")]
public sealed class ResumesController(ProfileFileStore files, ProfileAccess access, PlatformJobsContext db) : ControllerBase
{
    [HttpGet("{ownerId:int}/{fileName}")]
    public Task<IActionResult> Download(int ownerId, string fileName)
    {
        var reference = $"/api/resumes/{ownerId}/{fileName}";
        if (!ProfileFileStore.TryParse(reference, out _, out _)) return Task.FromResult<IActionResult>(BadRequest());
        return Serve(ownerId, reference);
    }

    [HttpGet("profile/{userId:int}")]
    public async Task<IActionResult> Profile(int userId)
    {
        var actor = User.GetUserId();
        if (actor == null) return Unauthorized();
        if (!await access.CanReadPrivateProfileAsync(actor.Value, userId)) return NotFound();
        var path = await db.UserProfiles.Where(p => p.UserId == userId).Select(p => p.ResumePath).SingleOrDefaultAsync();
        return await Serve(userId, path);
    }

    [HttpGet("application/{orderId:int}")]
    public async Task<IActionResult> Application(int orderId)
    {
        var actor = User.GetUserId();
        if (actor == null) return Unauthorized();
        var order = await db.Orders.AsNoTracking().Where(o => o.OrderId == orderId &&
            (o.UserId == actor.Value || db.CompanyUsers.Any(c => c.UserId == actor.Value && c.CompanyId == o.CompanyId &&
                c.Role.RoleScope == "Company" && c.Role.RoleName == "Owner")))
            .Select(o => new { o.UserId, o.ResumePath }).SingleOrDefaultAsync();
        if (order == null) return NotFound();
        return await Serve(order.UserId, order.ResumePath);
    }

    private async Task<IActionResult> Serve(int ownerId, string? reference)
    {
        var actor = User.GetUserId();
        if (actor == null) return Unauthorized();
        if (!await access.IsActiveAsync(actor.Value)) return NotFound();
        if (string.IsNullOrEmpty(reference)) return NotFound();
        if (!await access.CanDownloadAsync(actor.Value, ownerId, reference)) return NotFound();
        if (!files.Owns(ownerId, reference))
            return Conflict(new { code = "RESUME_MIGRATION_REQUIRED", message = "This legacy resume requires verified private-storage migration or a new upload." });
        var path = files.Resolve(ownerId, reference);
        if (!System.IO.File.Exists(path)) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'";
        var extension = Path.GetExtension(path);
        return PhysicalFile(path, extension == ".pdf" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "resume" + extension);
    }
}
