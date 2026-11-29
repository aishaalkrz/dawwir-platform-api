using System.Data.Common;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Services.Auth;
using PlatformJobsApi.Services.Auth.Interfaces;

internal sealed class SecurityReadFailureInterceptor : DbCommandInterceptor
{
    public string? FailTable { get; set; }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        if (FailTable != null && command.CommandText.Contains("[" + FailTable + "]", StringComparison.Ordinal))
            throw new InvalidOperationException("Synthetic account-security read failure.");
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}

internal sealed class NoSecurityTestEmail : IEmailService
{
    public Task SendEmailAsync(string to, string subject, string body) =>
        throw new InvalidOperationException("Email delivery is disabled in security tests.");
}

internal static class JwtAccountSecurityChecks
{
    public static async Task RunAsync(HttpClient client, PlatformJobsContext db, IServiceProvider services,
        byte[] signingKey, SecurityReadFailureInterceptor failures)
    {
        void Check(bool condition, string label)
        { if (!condition) throw new Exception("FAIL: " + label); Console.WriteLine("PASS DW54: " + label); }
        async Task Status(HttpResponseMessage response, HttpStatusCode expected, string label)
        { using (response) { Check(response.StatusCode == expected, label + " [" + (int)response.StatusCode + "]"); await response.Content.ReadAsByteArrayAsync(); } }
        void Use(string token) => client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        string Password() => "Aa1!" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
        var hasher = new PasswordHasher<User>();
        User Fixture(string label, string password) => new()
        {
            FullName = "DW54 synthetic " + label, Email = Guid.NewGuid().ToString("N") + "@example.invalid",
            NationalNumber = "999" + RandomNumberGenerator.GetInt32(10000000, 100000000),
            PasswordHash = hasher.HashPassword(null!, password), IsActive = true,
            NationalStatus = "Not Required", CreatedAt = DateTime.UtcNow
        };
        async Task<string> Login(User user, string password)
        {
            client.DefaultRequestHeaders.Authorization = null;
            using var response = await client.PostAsJsonAsync("/api/auth/login", new { user.Email, password });
            Check(response.IsSuccessStatusCode, "real login succeeds");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var token = json.RootElement.GetProperty("data").GetProperty("token").GetString()!;
            Use(token); return token;
        }
        var password = Password(); var adminPassword = Password();
        var user = Fixture("account", password); var admin = Fixture("administrator", adminPassword);
        db.Users.AddRange(user, admin); await db.SaveChangesAsync();
        var adminRole = await db.Roles.SingleAsync(r => r.RoleName == "Admin" && r.RoleScope == "System");
        db.UserRoles.Add(new UserRole { UserId = admin.UserId, RoleId = adminRole.RoleId, AssignedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        var token = await Login(user, password);
        await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.OK, "valid JWT authenticates protected request");
        var currentStamp = await db.Users.Where(u => u.UserId == user.UserId).Select(u => u.SecurityStamp).SingleAsync();
        string Token(bool expired = false, bool wrongKey = false, bool includeStamp = true)
        {
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.UserId.ToString()), new("sub", user.UserId.ToString()) };
            if (includeStamp) claims.Add(new Claim(AccountTokenValidator.StampClaim, currentStamp.ToString("D")));
            var jwt = new JwtSecurityToken("DW52", "DW52", claims,
                notBefore: DateTime.UtcNow.AddMinutes(-20), expires: DateTime.UtcNow.AddMinutes(expired ? -10 : 5),
                signingCredentials: new SigningCredentials(new SymmetricSecurityKey(wrongKey ? RandomNumberGenerator.GetBytes(64) : signingKey), SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(jwt);
        }
        Use(Token(expired: true)); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "expired JWT rejected");
        Use(Token(wrongKey: true)); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "invalid JWT signature rejected");
        Use(Token(includeStamp: false)); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "legacy unstamped JWT rejected");
        Use(token);
        foreach (var table in new[] { "Users", "UserRoles" })
        {
            failures.FailTable = table;
            try { await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "security-state read failure fails closed"); }
            finally { failures.FailTable = null; }
        }
        await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.OK, "normal authentication recovers after database read failure");

        // There is no password-change endpoint: exercise the existing tracked persistence path.
        db.ChangeTracker.Clear(); var stored = await db.Users.SingleAsync(u => u.UserId == user.UserId);
        password = Password(); stored.PasswordHash = hasher.HashPassword(stored, password);
        await db.SaveChangesAsync();
        Check(stored.SecurityStamp != currentStamp, "password update rotates durable security stamp");
        Use(token); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "old JWT rejected after password change");
        token = await Login(user, password);

        // Exercise the real reset endpoint without sending mail or exposing reset credentials.
        var reset = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        db.PasswordResetTokens.Add(new PasswordResetToken { UserId = user.UserId,
            Token = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(reset))), ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
        await db.SaveChangesAsync(); password = Password();
        await Status(await client.PostAsJsonAsync("/api/auth/reset-password", new { token = reset, newPassword = password }), HttpStatusCode.OK, "real password reset succeeds");
        Use(token); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "old JWT rejected after password reset");
        token = await Login(user, password);
        await Status(await client.PostAsJsonAsync("/api/auth/deactivate", new { reason = "Synthetic self deactivation" }), HttpStatusCode.OK, "real account deactivation succeeds");
        Use(token); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "JWT rejected immediately after deactivation");

        await Login(admin, adminPassword);
        await Status(await client.PostAsJsonAsync("/api/admin/users/activate", new { userId = user.UserId }), HttpStatusCode.OK, "administrator reactivation succeeds");
        Use(token); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "old JWT stays invalid after reactivation");
        token = await Login(user, password);
        await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.OK, "fresh login works after legitimate reactivation");

        await Login(admin, adminPassword);
        await Status(await client.PostAsJsonAsync("/api/admin/users/deactivate", new { userId = user.UserId, reason = "Synthetic administrator suspension" }), HttpStatusCode.OK, "administrator suspension succeeds");
        Use(token); await Status(await client.PostAsync("/api/auth/reactivate", null), HttpStatusCode.Unauthorized, "suspended user cannot self-reactivate using old JWT");
        try
        {
            await services.GetRequiredService<IAuthService>().ReactivateMyAccountAsync(user.UserId);
            throw new Exception("Self-reactivation unexpectedly succeeded.");
        }
        catch (AuthException ex) when (ex.Code == "ADMIN_REACTIVATION_REQUIRED")
        { Check(true, "self-reactivation service also refuses inactive accounts"); }
        Check(!await db.Users.Where(u => u.UserId == user.UserId).Select(u => u.IsActive).SingleAsync(), "administrator suspension remains in force");
        var adminToken = await Login(admin, adminPassword);
        await Status(await client.PostAsJsonAsync("/api/admin/users/activate", new { userId = user.UserId }), HttpStatusCode.OK, "administrator can restore suspended account");
        Use(token); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "pre-suspension JWT remains invalid after admin restoration");
        await Login(user, password); await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.OK, "fresh login after suspension restoration succeeds");

        var assignment = await db.UserRoles.SingleAsync(r => r.UserId == admin.UserId && r.RoleId == adminRole.RoleId);
        assignment.RevokedAt = DateTime.UtcNow; await db.SaveChangesAsync();
        Use(adminToken);
        await Status(await client.PostAsJsonAsync("/api/admin/users/activate", new { userId = user.UserId }), HttpStatusCode.Forbidden, "revoked Admin role cannot authorize stale JWT");
        await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.OK, "role revocation removes privilege without trusting embedded Admin claim");

        var deletedPassword = Password(); var deleted = Fixture("deleted", deletedPassword);
        db.Users.Add(deleted); await db.SaveChangesAsync(); var deletedToken = await Login(deleted, deletedPassword);
        db.Users.Remove(deleted); await db.SaveChangesAsync(); Use(deletedToken);
        await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "JWT of deleted fixture account rejected");
        Console.WriteLine("ALL DW-5.4 TARGETED CHECKS PASSED");
    }
}
