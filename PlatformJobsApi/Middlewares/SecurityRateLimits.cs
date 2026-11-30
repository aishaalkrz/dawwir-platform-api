using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.Helpers;

namespace PlatformJobsApi.Middlewares;

public sealed class RequestLimit
{
    public int PermitLimit { get; set; }
    public int WindowSeconds { get; set; }
}

public sealed class SecurityRateLimitOptions
{
    public int PartitionBuckets { get; set; } = 16384;
    public RequestLimit Login { get; set; } = new() { PermitLimit = 20, WindowSeconds = 60 };
    public RequestLimit Registration { get; set; } = new() { PermitLimit = 10, WindowSeconds = 600 };
    public RequestLimit Recovery { get; set; } = new() { PermitLimit = 5, WindowSeconds = 600 };
    public RequestLimit Reset { get; set; } = new() { PermitLimit = 10, WindowSeconds = 600 };
    public RequestLimit Upload { get; set; } = new() { PermitLimit = 30, WindowSeconds = 60 };
    public RequestLimit UploadIp { get; set; } = new() { PermitLimit = 120, WindowSeconds = 60 };
    public int RecoveryMinimumMilliseconds { get; set; } = 750;
    public int RecoveryJitterMilliseconds { get; set; } = 150;

    public bool IsValid() => PartitionBuckets is >= 256 and <= 65536 &&
        RecoveryMinimumMilliseconds is >= 0 and <= 10000 && RecoveryJitterMilliseconds is >= 0 and <= 2000 &&
        new[] { Login, Registration, Recovery, Reset, Upload, UploadIp }.All(x =>
            x != null && x.PermitLimit is >= 1 and <= 100000 && x.WindowSeconds is >= 1 and <= 86400);
}

public static class SecurityRateLimits
{
    public static IServiceCollection AddSecurityRateLimits(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection("SecurityRateLimits").Get<SecurityRateLimitOptions>() ?? new();
        if (!settings.IsValid()) throw new InvalidOperationException("Invalid security rate limit configuration.");
        services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = action =>
        {
            var errors = action.ModelState.Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(_ => "Invalid value for this field.").ToArray());
            return new BadRequestObjectResult(new ValidationProblemDetails(errors));
        });
        services.AddOptions<SecurityRateLimitOptions>().Bind(configuration.GetSection("SecurityRateLimits"))
            .Validate(x => x.IsValid(), "Invalid security rate limit configuration.").ValidateOnStart();
        var salt = RandomNumberGenerator.GetBytes(32);
        // Finite salted buckets bound memory even when attackers rotate addresses/accounts.
        int Bucket(string key) => (int)(BinaryPrimitives.ReadUInt32LittleEndian(
            HMACSHA256.HashData(salt, Encoding.UTF8.GetBytes(key))) % (uint)settings.PartitionBuckets);
        string Ip(HttpContext c)
        {
            var ip = c.Connection.RemoteIpAddress;
            return (ip?.IsIPv4MappedToIPv6 == true ? ip.MapToIPv4() : ip)?.ToString() ?? "unknown";
        }
        RateLimitPartition<int> Partition(string key, RequestLimit limit) =>
            RateLimitPartition.GetFixedWindowLimiter(Bucket(key), _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit.PermitLimit, Window = TimeSpan.FromSeconds(limit.WindowSeconds),
                QueueLimit = 0, AutoReplenishment = true
            });
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellation) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                    context.HttpContext.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retry.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
                await context.HttpContext.Response.WriteAsJsonAsync(new { code = "RATE_LIMITED", message = "Too many requests. Please try again later." }, cancellation);
            };
            options.AddPolicy("login", c => Partition(Ip(c), settings.Login));
            options.AddPolicy("registration", c => Partition(Ip(c), settings.Registration));
            options.AddPolicy("recovery", c => Partition(Ip(c), settings.Recovery));
            options.AddPolicy("reset", c => Partition(Ip(c), settings.Reset));
            options.AddPolicy("upload", c => Partition(c.User.GetUserId() is int id ? "user:" + id : "ip:" + Ip(c), settings.Upload));
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, int>(c =>
                c.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == "upload"
                    ? Partition(Ip(c), settings.UploadIp) : RateLimitPartition.GetNoLimiter(-1));
        });
        return services;
    }
}
