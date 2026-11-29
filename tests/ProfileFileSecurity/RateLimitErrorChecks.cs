using System.Data.Common;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using PlatformJobsApi.Auth;
using PlatformJobsApi.Data;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Middlewares;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services;
using PlatformJobsApi.Services.Interfaces;
using SkiaSharp;
using PlatformJobsApi.Services.Auth;
using PlatformJobsApi.Services.Auth.Interfaces;
using PlatformJobsApi.Services.Files;

internal sealed class ErrorDetailInterceptor : DbCommandInterceptor
{
    public bool Fail { get; set; }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        if (Fail) throw new InvalidOperationException("SYNTHETIC_SQL_PRIVATE_DETAIL C:\\private\\fixture.sql");
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}

internal sealed class RecoveryMailStub : IEmailService
{
    public int Calls { get; private set; }
    public bool Fail { get; set; }
    public async Task SendEmailAsync(string to, string subject, string body)
    {
        Calls++;
        await Task.Delay(25);
        if (Fail) throw new IOException("SYNTHETIC_MAIL_PRIVATE_DETAIL");
    }
}

internal sealed class DiagnosticCapture : ILogger
{
    public string Text { get; private set; } = "";
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel level) => true;
    public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    { if (exception != null) throw new Exception("Raw exception must never be attached to a diagnostic event."); Text += formatter(state, exception); }
}

internal static class RateLimitErrorChecks
{
    private static void Check(bool value, string label)
    { if (!value) throw new Exception("FAIL DW57: " + label); Console.WriteLine("PASS DW57: " + label); }

    public static async Task RunAsync(string connection)
    {
        var failure = new ErrorDetailInterceptor();
        await using var db = new PlatformJobsContext(new DbContextOptionsBuilder<PlatformJobsContext>().UseSqlServer(connection).AddInterceptors(failure).Options);
        if (await db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS [Value]").SingleAsync() != "Dawwir_Test") throw new InvalidOperationException("Wrong test database.");
        var before = await db.Users.CountAsync();
        var password = "Aa1!" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
        User Fixture(bool active) => new() { FullName = "DW57 synthetic fixture", Email = Guid.NewGuid().ToString("N") + "@example.invalid",
            NationalNumber = "999" + RandomNumberGenerator.GetInt32(10000000, 100000000), NationalStatus = "Not Required", IsActive = active,
            PasswordHash = new PasswordHasher<User>().HashPassword(null!, password), CreatedAt = DateTime.UtcNow };
        var first = Fixture(true); var second = Fixture(true); var inactive = Fixture(false);
        var fixtures = new[] { first, second, inactive };
        var temporary = Path.Combine(Path.GetTempPath(), "dawwir-dw57-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(temporary, "wwwroot"));
        try
        {
            db.Users.AddRange(fixtures); await db.SaveChangesAsync();
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production", ContentRootPath = temporary, WebRootPath = Path.Combine(temporary, "wwwroot") });
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            builder.Configuration["Jwt:Key"] = key; builder.Configuration["Jwt:Issuer"] = "DW57"; builder.Configuration["Jwt:Audience"] = "DW57";
            builder.Configuration["ProfileFiles:PrivateRoot"] = Path.Combine(temporary, "private");
            builder.Configuration["ProfileFiles:PhotoRoot"] = Path.Combine(temporary, "photos");
            foreach (var policy in new[] { "Login", "Registration", "Recovery", "Reset", "Upload", "UploadIp" })
            {
                builder.Configuration[$"SecurityRateLimits:{policy}:PermitLimit"] = policy == "UploadIp" ? "30" : "3";
                builder.Configuration[$"SecurityRateLimits:{policy}:WindowSeconds"] = "3";
            }
            builder.Configuration["SecurityRateLimits:RecoveryMinimumMilliseconds"] = "150";
            builder.Configuration["SecurityRateLimits:RecoveryJitterMilliseconds"] = "0";
            builder.Services.AddSecurityRateLimits(builder.Configuration);
            builder.Services.AddSingleton(db); builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<IAuthService, AuthService>(); builder.Services.AddScoped<IJwtService, JwtService>();
            builder.Services.AddScoped<IUserRepository, UserRepository>(); builder.Services.AddScoped<IUserRoleRepository, UserRoleRepository>();
            builder.Services.AddScoped<ICompanyRepository, CompanyRepository>(); builder.Services.AddScoped<ICompanyUserRepository, CompanyUserRepository>();
            builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
            var email = new RecoveryMailStub(); builder.Services.AddSingleton<IEmailService>(email);
            builder.Services.AddScoped<IUserProfileService, UserProfileService>();
            builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
            builder.Services.AddScoped<IProfileCompletenessService, ProfileCompletenessService>();
            builder.Services.AddScoped<ProfileFileStore>(); builder.Services.AddScoped<ProfileAccess>();
            builder.Services.AddScoped<AccountTokenValidator>();
            builder.Services.AddControllers().AddApplicationPart(typeof(AuthController).Assembly).AddSafeModelState();
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
            {
                o.MapInboundClaims = false; o.IncludeErrorDetails = false;
                o.Events = new JwtBearerEvents { OnTokenValidated = c => c.HttpContext.RequestServices.GetRequiredService<AccountTokenValidator>().ValidateAsync(c) };
                o.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = true, ValidIssuer = "DW57", ValidateAudience = true,
                    ValidAudience = "DW57", ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    ValidateLifetime = true, NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier, RoleClaimType = System.Security.Claims.ClaimTypes.Role };
            });
            builder.Services.AddAuthorization();
            await using var app = builder.Build();
            app.UseMiddleware<ExceptionMiddleware>(); app.UseRouting(); app.UseAuthentication(); app.UseRateLimiter(); app.UseAuthorization(); app.MapControllers();
            await app.StartAsync();
            var uploadRoutes = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
                .Where(e => e.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == "upload").ToArray();
            Check(uploadRoutes.Length == 4, "all four existing upload routes carry the shared upload policy");
            var diagnostic = new DiagnosticCapture();
            SafeErrors.Log(diagnostic, new InvalidOperationException("SYNTHETIC_PRIVATE_PASSWORD_TOKEN_PERSONAL_DATA"));
            Check(diagnostic.Text.Contains("InvalidOperationException") && !diagnostic.Text.Contains("SYNTHETIC_PRIVATE"), "diagnostics retain exception classification without raw messages or sensitive data");
            var address = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
            using var client = new HttpClient { BaseAddress = address };
            using var other = new HttpClient(new SocketsHttpHandler { ConnectCallback = async (c, ct) =>
            {
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                try { socket.Bind(new IPEndPoint(IPAddress.Parse("127.0.0.2"), 0)); await socket.ConnectAsync(c.DnsEndPoint, ct); return new NetworkStream(socket, true); }
                catch { socket.Dispose(); throw; }
            } }) { BaseAddress = address };
            async Task<string> Login(User user)
            {
                using var response = await client.PostAsJsonAsync("/api/auth/login", new { user.Email, password });
                Check(response.StatusCode == HttpStatusCode.OK, "normal login succeeds");
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                return json.RootElement.GetProperty("data").GetProperty("token").GetString()!;
            }
            var token = await Login(first); var secondToken = await Login(second);
            await client.PostAsJsonAsync("/api/auth/login", new { email = first.Email, password = "wrong" });
            using (var limited = await client.PostAsJsonAsync("/api/auth/login", new { email = first.Email, password }))
                Check(limited.StatusCode == HttpStatusCode.TooManyRequests && limited.Headers.RetryAfter?.Delta > TimeSpan.Zero, "login limit returns 429 with Retry-After");
            client.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.1");
            using (var limited = await client.PostAsJsonAsync("/api/auth/login", new { email = first.Email, password }))
                Check(limited.StatusCode == HttpStatusCode.TooManyRequests, "untrusted forwarded IP cannot bypass limits");
            using (var independent = await other.PostAsJsonAsync("/api/auth/login", new { email = first.Email, password }))
                Check(independent.StatusCode == HttpStatusCode.OK, "independent actual connection IP has a separate partition");

            var recoveries = new List<string>(); var times = new List<double>();
            foreach (var addressEmail in new[] { first.Email, Guid.NewGuid().ToString("N") + "@example.invalid", inactive.Email })
            {
                var clock = Stopwatch.StartNew(); using var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = addressEmail });
                times.Add(clock.Elapsed.TotalMilliseconds); recoveries.Add(await response.Content.ReadAsStringAsync());
                Check(response.StatusCode == HttpStatusCode.OK, "recovery returns generic success independent of eligibility");
            }
            Check(recoveries.Distinct().Count() == 1 && email.Calls == 1 && times.All(t => t >= 140), "existing, missing and inactive recovery bodies match with minimum timing; only eligible account reaches email stub");
            using (var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = first.Email }))
                Check(response.StatusCode == HttpStatusCode.TooManyRequests, "recovery flooding rejected");
            email.Fail = true;
            using (var response = await other.PostAsJsonAsync("/api/auth/forgot-password", new { email = first.Email }))
                Check(response.StatusCode == HttpStatusCode.OK && await response.Content.ReadAsStringAsync() == recoveries[0], "email failure is indistinguishable and never sends real mail");
            using (var response = await other.PostAsJsonAsync("/api/auth/forgot-password", new { email = "invalid" }))
                Check(response.StatusCode == HttpStatusCode.BadRequest && (await response.Content.ReadAsStringAsync()).Contains("Invalid email format."), "malformed recovery email remains a useful validation error");
            foreach (var route in new[] { "register-user", "register-company", "reset-password" })
            {
                // Company and seeker registration deliberately share one policy budget.
                for (var i = 0; i < (route == "register-company" ? 0 : 3); i++) await client.PostAsJsonAsync("/api/auth/" + route, new { });
                using var response = await client.PostAsJsonAsync("/api/auth/" + route, new { });
                Check(response.StatusCode == HttpStatusCode.TooManyRequests, route + " excessive requests rejected before model binding");
            }
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            // Empty uploads are invalid, but consume the protected account's request budget.
            for (var i = 0; i < 3; i++) await client.PostAsync("/api/uploads/resume", new MultipartFormDataContent());
            using (var response = await client.PostAsync("/api/uploads/resume", new MultipartFormDataContent()))
                Check(response.StatusCode == HttpStatusCode.TooManyRequests, "upload account limit enforced");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secondToken);
            using (var response = await client.PostAsync("/api/uploads/resume", new MultipartFormDataContent()))
                Check(response.StatusCode != HttpStatusCode.TooManyRequests, "different authenticated upload account behind same IP remains usable");
            await Task.Delay(TimeSpan.FromSeconds(3.1));
            client.DefaultRequestHeaders.Authorization = null;
            using (var response = await client.PostAsJsonAsync("/api/auth/login", new { email = first.Email, password }))
                Check(response.StatusCode == HttpStatusCode.OK, "rate-limit budget recovers after configured window");
            failure.Fail = true;
            using (var response = await client.PostAsJsonAsync("/api/auth/login", new { email = first.Email, password }))
                Check(response.StatusCode == HttpStatusCode.InternalServerError && !(await response.Content.ReadAsStringAsync()).Contains("PRIVATE_DETAIL"), "login controller sanitizes injected database errors");
            using (var response = await client.PostAsJsonAsync("/api/auth/register-user", new { fullName = "Synthetic", email = Guid.NewGuid().ToString("N") + "@gmail.com", nationalNumber = "99912345678", password }))
                Check(response.StatusCode == HttpStatusCode.BadRequest && !(await response.Content.ReadAsStringAsync()).Contains("PRIVATE_DETAIL"), "registration controller sanitizes injected database errors and preserves status");
            failure.Fail = false; db.ChangeTracker.Clear();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            await File.WriteAllTextAsync(Path.Combine(temporary, "photos"), "synthetic obstruction");
            using (var form = new MultipartFormDataContent())
            {
                using var bitmap = new SKBitmap(2, 2); using var image = SKImage.FromBitmap(bitmap);
                using var encoded = image.Encode(SKEncodedImageFormat.Png, 100); var png = encoded.ToArray();
                form.Add(new ByteArrayContent(png), "file", "synthetic.png");
                using var response = await client.PostAsync($"/api/profiles/{first.UserId}/photo-upload", form);
                var body = await response.Content.ReadAsStringAsync();
                Check(response.StatusCode == HttpStatusCode.InternalServerError && !body.Contains(temporary) && !body.Contains("IOException") && body.Contains("Unexpected server error."), "global handler hides actual filesystem exception paths");
            }
            client.DefaultRequestHeaders.Authorization = null;
            using (var response = await client.PostAsJsonAsync("/api/auth/register-user", new { fullName = "Synthetic", email = Guid.NewGuid().ToString("N") + "@gmail.com", nationalNumber = "99912345678", password = "weak" }))
                Check(response.StatusCode == HttpStatusCode.BadRequest && (await response.Content.ReadAsStringAsync()).Contains("Password must"), "legitimate password validation remains usable");
            using (var response = await client.PostAsync("/api/auth/reset-password", new StringContent("{\"newPassword\":123}", Encoding.UTF8, "application/json")))
            {
                var body = await response.Content.ReadAsStringAsync();
                Check(response.StatusCode == HttpStatusCode.BadRequest && body.Contains("errors") && !body.Contains("System.String") && !body.Contains("123"), "binding errors retain field structure without raw conversion details or attempted values");
            }
            await app.StopAsync();
            Console.WriteLine("ALL DW-5.7 RATE LIMIT AND ERROR CHECKS PASSED");
        }
        finally
        {
            failure.Fail = false; db.ChangeTracker.Clear();
            await using var cleanup = await db.Database.BeginTransactionAsync();
            var ids = fixtures.Where(u => u.UserId > 0).Select(u => u.UserId).ToArray();
            await db.PasswordResetTokens.Where(t => ids.Contains(t.UserId)).ExecuteDeleteAsync();
            foreach (var fixture in fixtures.Where(u => u.UserId > 0))
                await db.Users.Where(u => u.UserId == fixture.UserId && u.Email == fixture.Email).ExecuteDeleteAsync();
            await cleanup.CommitAsync();
            Check(await db.Users.CountAsync() == before, "only newly created DW57 fixtures removed; original user count preserved");
        }
    }
}
