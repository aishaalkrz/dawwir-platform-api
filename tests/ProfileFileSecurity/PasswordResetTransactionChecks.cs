using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Auth.Forget_Password;
using PlatformJobsApi.DTOs.Auth.Reset_Password;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.Services.Auth;
using PlatformJobsApi.Services.Auth.Interfaces;

internal sealed class AccountWriteFailureInterceptor : DbCommandInterceptor
{
    public string? FailTable { get; set; }
    public bool FailRoleRead { get; set; }
    public int UserInsertCommands { get; private set; }
    private void Inspect(DbCommand command)
    {
        var sql = command.CommandText;
        var write = Regex.IsMatch(sql, @"\b(INSERT|UPDATE|DELETE|MERGE)\b", RegexOptions.IgnoreCase);
        if (sql.Contains("INSERT INTO [Users]", StringComparison.Ordinal)) UserInsertCommands++;
        if ((write && FailTable != null && sql.Contains("[" + FailTable + "]", StringComparison.Ordinal)) ||
            (FailRoleRead && !write && sql.Contains("[Roles]", StringComparison.Ordinal)))
            throw new InvalidOperationException("Synthetic required database-write/prerequisite failure.");
    }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    { Inspect(command); return base.ReaderExecutingAsync(command, eventData, result, cancellationToken); }
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    { Inspect(command); return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken); }
}

internal sealed class ResetClaimBarrier : DbCommandInterceptor
{
    private int _arrivals;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains("UPDATE", StringComparison.Ordinal) && command.CommandText.Contains("[PasswordResetTokens]", StringComparison.Ordinal))
        {
            if (Interlocked.Increment(ref _arrivals) == 2) _ready.TrySetResult();
            await _ready.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        }
        return result;
    }
}

internal sealed class TransactionAwareNoEmail(PlatformJobsContext db) : IEmailService
{
    public bool CalledOutsideTransaction { get; private set; }
    public Task SendEmailAsync(string to, string subject, string body)
    {
        CalledOutsideTransaction = db.Database.CurrentTransaction == null;
        // Deliberately fail without storing any mail contents or sending anything externally.
        throw new InvalidOperationException("Synthetic email-delivery failure.");
    }
}

internal static class PasswordResetTransactionChecks
{
    private static string Password() => "Aa1!" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
    private static string Number() => "999" + RandomNumberGenerator.GetInt32(10000000, 100000000);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static void Check(bool value, string label)
    { if (!value) throw new Exception("FAIL: " + label); Console.WriteLine("PASS DW56: " + label); }
    private static AuthService Auth(PlatformJobsContext db, IEmailService email) => new(new UserRepository(db), new UserRoleRepository(db),
        new CompanyRepository(db), new CompanyUserRepository(db), new JwtService(new ConfigurationBuilder().Build()),
        new PasswordResetTokenRepository(db), email, Options.Create(new PlatformJobsApi.Options.PasswordResetOptions()), db);

    // Independent committed connections are essential for a real SQL concurrency test.
    // Only this newly created synthetic fixture is committed, and it is removed in finally.
    public static async Task ConcurrentAsync(string connection)
    {
        await using var setup = new PlatformJobsContext(new DbContextOptionsBuilder<PlatformJobsContext>().UseSqlServer(connection).Options);
        var originalCount = await setup.Users.CountAsync();
        var initial = Password(); var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var user = new User { FullName = "DW56 concurrent fixture", Email = Guid.NewGuid().ToString("N") + "@example.invalid",
            NationalNumber = Number(), NationalStatus = "Not Required", IsActive = true, CreatedAt = DateTime.UtcNow,
            PasswordHash = new PasswordHasher<User>().HashPassword(null!, initial) };
        try
        {
            setup.Users.Add(user); await setup.SaveChangesAsync();
            setup.PasswordResetTokens.Add(new PasswordResetToken { UserId = user.UserId, Token = Hash(rawToken), ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
            await setup.SaveChangesAsync(); var oldStamp = user.SecurityStamp;
            var barrier = new ResetClaimBarrier();
            var options = new DbContextOptionsBuilder<PlatformJobsContext>().UseSqlServer(connection).AddInterceptors(barrier).Options;
            await using var first = new PlatformJobsContext(options); await using var second = new PlatformJobsContext(options);
            var passwords = new[] { Password(), Password() };
            async Task<bool> Attempt(PlatformJobsContext db, string password)
            {
                try { return await Auth(db, new NoSecurityTestEmail()).ResetPasswordAsync(new ResetPasswordRequest { Token = rawToken, NewPassword = password }); }
                catch (Exception ex) when (ex.Message == "Token invalid or expired.") { return false; }
            }
            var attempts = await Task.WhenAll(Attempt(first, passwords[0]), Attempt(second, passwords[1]));
            Check(attempts.Count(x => x) == 1, "two independent simultaneous SQL reset claims produce exactly one success");
            var saved = await setup.Users.AsNoTracking().SingleAsync(u => u.UserId == user.UserId);
            var hasher = new PasswordHasher<User>();
            Check(hasher.VerifyHashedPassword(saved, saved.PasswordHash, passwords[attempts[0] ? 0 : 1]) != PasswordVerificationResult.Failed &&
                hasher.VerifyHashedPassword(saved, saved.PasswordHash, passwords[attempts[0] ? 1 : 0]) == PasswordVerificationResult.Failed,
                "only the winning concurrent password is persisted");
            Check(saved.SecurityStamp != oldStamp && await setup.PasswordResetTokens.Where(t => t.UserId == user.UserId).AllAsync(t => t.IsUsed), "token claim, password and session stamp commit together");
            // Use a real owned transaction, not the outer rollback harness, to verify email ordering.
            setup.ChangeTracker.Clear(); var mail = new TransactionAwareNoEmail(setup);
            try { await Auth(setup, mail).ForgotPasswordAsync(new ForgotPasswordRequest { Email = user.Email }); }
            catch (InvalidOperationException ex) when (ex.Message == "Synthetic email-delivery failure.") { }
            Check(mail.CalledOutsideTransaction && await setup.PasswordResetTokens.CountAsync(t => t.UserId == user.UserId && !t.IsUsed) == 1,
                "email is attempted only after token issuance commits; no real email sent");
        }
        finally
        {
            if (user.UserId > 0)
            {
                setup.ChangeTracker.Clear(); await using var cleanup = await setup.Database.BeginTransactionAsync();
                await setup.PasswordResetTokens.Where(t => t.UserId == user.UserId).ExecuteDeleteAsync();
                await setup.Users.Where(u => u.UserId == user.UserId && u.Email == user.Email).ExecuteDeleteAsync();
                await cleanup.CommitAsync();
            }
            Check(await setup.Users.CountAsync() == originalCount, "committed concurrency fixture removed; original users preserved");
        }
    }

    public static async Task RunAsync(HttpClient client, PlatformJobsContext db, AccountWriteFailureInterceptor failures)
    {
        async Task Status(HttpResponseMessage response, HttpStatusCode expected, string label)
        { using (response) { Check(response.StatusCode == expected, label + " [" + (int)response.StatusCode + "]"); await response.Content.ReadAsByteArrayAsync(); } }
        object Registration(string email, string national) => new { fullName = "DW56 seeker", email, nationalNumber = national, password = Password() };
        object Company(string email, string national, string name, string size = "1-10") => new
        { fullName = "DW56 Owner", email, nationalNumber = national, password = Password(), companyName = name, industry = "Synthetic",
            city = "Synthetic", state = "Synthetic", country = "Synthetic", website = "https://example.invalid", sizeRange = size };
        async Task<string> Counts() => JsonSerializer.Serialize(new { users = await db.Users.CountAsync(), profiles = await db.UserProfiles.CountAsync(),
            roles = await db.UserRoles.CountAsync(), companies = await db.Companies.CountAsync(), members = await db.CompanyUsers.CountAsync() });
        client.DefaultRequestHeaders.Authorization = null;
        var mail = Guid.NewGuid().ToString("N") + "@gmail.com";
        await Status(await client.PostAsJsonAsync("/api/auth/register-user", Registration(mail, Number())), HttpStatusCode.OK, "job seeker registration succeeds");
        var registered = await db.Users.AsNoTracking().SingleAsync(u => u.Email == mail);
        Check(await db.UserProfiles.AnyAsync(p => p.UserId == registered.UserId) && await db.UserRoles.AnyAsync(r => r.UserId == registered.UserId && r.Role.RoleName == "User" && r.Role.RoleScope == "System"), "seeker profile and expected role persist together");
        var companyMail = Guid.NewGuid().ToString("N") + "@gmail.com"; var companyName = "DW56 " + Guid.NewGuid().ToString("N");
        await Status(await client.PostAsJsonAsync("/api/auth/register-company", Company(companyMail, Number(), companyName)), HttpStatusCode.OK, "company registration succeeds");
        Check(await db.CompanyUsers.AnyAsync(c => c.Company.CompanyName == companyName && c.User.Email == companyMail && c.Role.RoleName == "Owner" && c.Role.RoleScope == "Company"), "company, Owner account and scoped membership persist together");
        var before = await Counts(); var inserts = failures.UserInsertCommands;
        await Status(await client.PostAsJsonAsync("/api/auth/register-company", Company(Guid.NewGuid().ToString("N") + "@gmail.com", Number(), "DW56 invalid " + Guid.NewGuid(), "invalid")), HttpStatusCode.BadRequest, "invalid company prerequisites rejected");
        Check(before == await Counts() && inserts == failures.UserInsertCommands, "prerequisite rejection occurs before user insertion");
        failures.FailRoleRead = true;
        try { await Status(await client.PostAsJsonAsync("/api/auth/register-user", Registration(Guid.NewGuid().ToString("N") + "@gmail.com", Number())), HttpStatusCode.BadRequest, "unverifiable registration role rejected"); }
        finally { failures.FailRoleRead = false; db.ChangeTracker.Clear(); }
        Check(before == await Counts(), "role prerequisite failure leaves no partial registration");
        foreach (var table in new[] { "UserRoles", "Companies", "CompanyUsers" })
        {
            failures.FailTable = table;
            try
            {
                var path = table == "UserRoles" ? "/api/auth/register-user" : "/api/auth/register-company";
                var body = table == "UserRoles" ? Registration(Guid.NewGuid().ToString("N") + "@gmail.com", Number()) : Company(Guid.NewGuid().ToString("N") + "@gmail.com", Number(), "DW56 failed " + Guid.NewGuid());
                await Status(await client.PostAsJsonAsync(path, body), HttpStatusCode.BadRequest, "required registration write failure rejected");
            }
            finally { failures.FailTable = null; db.ChangeTracker.Clear(); }
            Check(before == await Counts(), "earlier successful registration writes roll back with later required failure");
        }

        var password = Password(); var adminPassword = Password();
        User Fixture(string label, string pwd) => new() { FullName = "DW56 " + label, Email = Guid.NewGuid().ToString("N") + "@example.invalid", NationalNumber = Number(),
            IsActive = true, NationalStatus = "Not Required", CreatedAt = DateTime.UtcNow, PasswordHash = new PasswordHasher<User>().HashPassword(null!, pwd) };
        var target = Fixture("account", password); var admin = Fixture("admin", adminPassword); db.Users.AddRange(target, admin); await db.SaveChangesAsync();
        var adminRole = await db.Roles.SingleAsync(r => r.RoleName == "Admin" && r.RoleScope == "System");
        db.UserRoles.Add(new UserRole { UserId = admin.UserId, RoleId = adminRole.RoleId, AssignedAt = DateTime.UtcNow }); await db.SaveChangesAsync();
        async Task<string> Login(User user, string pwd)
        {
            client.DefaultRequestHeaders.Authorization = null;
            using var response = await client.PostAsJsonAsync("/api/auth/login", new { user.Email, password = pwd }); Check(response.IsSuccessStatusCode, "fixture login succeeds");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("token").GetString()!;
            client.DefaultRequestHeaders.Authorization = new("Bearer", token); return token;
        }
        var jwt = await Login(target, password);
        var reset = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        db.PasswordResetTokens.Add(new PasswordResetToken { UserId = target.UserId, Token = Hash(reset), ExpiresAt = DateTime.UtcNow.AddMinutes(5) }); await db.SaveChangesAsync();
        var initial = await db.Users.AsNoTracking().Where(u => u.UserId == target.UserId).Select(u => new { u.PasswordHash, u.SecurityStamp }).SingleAsync();
        var resetPassword = Password(); failures.FailTable = "Users";
        try { await Status(await client.PostAsJsonAsync("/api/auth/reset-password", new { token = reset, newPassword = resetPassword }), HttpStatusCode.InternalServerError, "injected password write failure rejected"); }
        finally { failures.FailTable = null; db.ChangeTracker.Clear(); }
        var unchanged = await db.Users.AsNoTracking().Where(u => u.UserId == target.UserId).Select(u => new { u.PasswordHash, u.SecurityStamp }).SingleAsync();
        Check(initial.Equals(unchanged) && !await db.PasswordResetTokens.Where(t => t.UserId == target.UserId).Select(t => t.IsUsed).SingleAsync(), "password failure rolls back token claim, password and stamp");
        await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.OK, "failed reset preserves existing JWT");
        await Status(await client.PostAsJsonAsync("/api/auth/reset-password", new { token = reset, newPassword = resetPassword }), HttpStatusCode.OK, "valid token remains usable after password write failure");
        await Status(await client.GetAsync("/api/profiles/me"), HttpStatusCode.Unauthorized, "successful reset invalidates previous JWT"); password = resetPassword;
        await Status(await client.PostAsJsonAsync("/api/auth/reset-password", new { token = reset, newPassword = Password() }), HttpStatusCode.BadRequest, "consumed reset token rejected");
        var expired = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        db.PasswordResetTokens.Add(new PasswordResetToken { UserId = target.UserId, Token = Hash(expired), ExpiresAt = DateTime.UtcNow.AddMinutes(-1) }); await db.SaveChangesAsync();
        await Status(await client.PostAsJsonAsync("/api/auth/reset-password", new { token = expired, newPassword = Password() }), HttpStatusCode.BadRequest, "expired reset token rejected");
        await Status(await client.PostAsJsonAsync("/api/auth/reset-password", new { token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)), newPassword = Password() }), HttpStatusCode.BadRequest, "invalid reset token rejected");
        await Login(target, password); var stamp = await db.Users.Where(u => u.UserId == target.UserId).Select(u => u.SecurityStamp).SingleAsync();
        var audits = await db.UsersAudits.CountAsync(); failures.FailTable = "UsersAudit";
        try { await Status(await client.PostAsJsonAsync("/api/auth/deactivate", new { reason = "Synthetic" }), HttpStatusCode.BadRequest, "self deactivation audit write failure rejected"); }
        finally { failures.FailTable = null; db.ChangeTracker.Clear(); }
        Check(await db.Users.AnyAsync(u => u.UserId == target.UserId && u.IsActive && u.SecurityStamp == stamp) && await db.UsersAudits.CountAsync() == audits, "deactivation and stamp roll back when audit write fails");
        await Status(await client.PostAsJsonAsync("/api/auth/deactivate", new { reason = "Synthetic" }), HttpStatusCode.OK, "self deactivation succeeds with audit");
        Check(await db.UsersAudits.AnyAsync(a => a.UserId == target.UserId && a.Action == "Deactivate Account"), "self deactivation audit is present");
        await Login(admin, adminPassword); audits = await db.UsersAudits.CountAsync(); failures.FailTable = "UsersAudit";
        try { await Status(await client.PostAsJsonAsync("/api/admin/users/activate", new { userId = target.UserId }), HttpStatusCode.InternalServerError, "admin activation audit write failure rejected"); }
        finally { failures.FailTable = null; db.ChangeTracker.Clear(); }
        Check(!await db.Users.Where(u => u.UserId == target.UserId).Select(u => u.IsActive).SingleAsync() && audits == await db.UsersAudits.CountAsync(), "activation cannot persist without its audit");
        await Status(await client.PostAsJsonAsync("/api/admin/users/activate", new { userId = target.UserId }), HttpStatusCode.OK, "admin activation succeeds with audit");
        Check(await db.UsersAudits.AnyAsync(a => a.UserId == admin.UserId && a.Action == $"Activate Account (By Admin) -> TargetUserId={target.UserId}"), "admin activation audit retains valid actor and target ID");
        audits = await db.UsersAudits.CountAsync(); failures.FailTable = "UsersAudit";
        try { await Status(await client.PostAsJsonAsync("/api/admin/users/deactivate", new { userId = target.UserId, reason = "Synthetic" }), HttpStatusCode.InternalServerError, "admin deactivation audit write failure rejected"); }
        finally { failures.FailTable = null; db.ChangeTracker.Clear(); }
        Check(await db.Users.AnyAsync(u => u.UserId == target.UserId && u.IsActive) && audits == await db.UsersAudits.CountAsync(), "admin deactivation cannot persist without audit");
        await Login(target, password); failures.FailTable = "UsersAudit";
        try { await Status(await client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/auth/delete-account") { Content = JsonContent.Create(new { reason = "Synthetic" }) }), HttpStatusCode.BadRequest, "self deletion audit write failure rejected"); }
        finally { failures.FailTable = null; db.ChangeTracker.Clear(); }
        Check(await db.Users.AnyAsync(u => u.UserId == target.UserId), "failed self deletion preserves account");
        await Status(await client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/auth/delete-account") { Content = JsonContent.Create(new { reason = "Synthetic" }) }), HttpStatusCode.OK, "self deletion succeeds atomically");
        Check(!await db.Users.AnyAsync(u => u.UserId == target.UserId) && await db.UsersAudits.AnyAsync(a => a.UserId == null && a.Action.Contains($"TargetUserId={target.UserId}")), "self deletion retains audit with nullable valid reference and target identity");
        var removed = Fixture("admin deletion", Password()); db.Users.Add(removed); await db.SaveChangesAsync(); await Login(admin, adminPassword);
        audits = await db.UsersAudits.CountAsync(); failures.FailTable = "UsersAudit";
        try { await Status(await client.PostAsJsonAsync("/api/admin/users/hard-delete", new { userId = removed.UserId }), HttpStatusCode.InternalServerError, "admin deletion audit write failure rejected"); }
        finally { failures.FailTable = null; db.ChangeTracker.Clear(); }
        Check(await db.Users.AnyAsync(u => u.UserId == removed.UserId) && audits == await db.UsersAudits.CountAsync(), "failed admin deletion preserves account and audit consistency");
        await Status(await client.PostAsJsonAsync("/api/admin/users/hard-delete", new { userId = removed.UserId }), HttpStatusCode.OK, "admin deletion succeeds atomically");
        Check(!await db.Users.AnyAsync(u => u.UserId == removed.UserId) && await db.UsersAudits.AnyAsync(a => a.UserId == admin.UserId && a.Action == $"Hard Delete Account (By Admin) -> TargetUserId={removed.UserId}"), "admin deletion audit references surviving actor");
        Console.WriteLine("ALL DW-5.6 TRANSACTION CHECKS PASSED");
    }
}
