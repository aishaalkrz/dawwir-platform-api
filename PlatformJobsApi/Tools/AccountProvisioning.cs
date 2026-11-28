using System.Data;
using System.Net.Mail;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Tools;

// Runs before the web host is configured: no hosted services or HTTP listeners.
internal static class AccountProvisioning
{
    private sealed class ProvisioningException(string message) : Exception(message);
    private sealed record Account(string Email, string Name, string Key, string? CompanyRole);

    public static async Task<int> RunAsync(string[] args)
    {
        try
        {
            if (args.Length != 5 || args[1] != "--confirm-server" || args[3] != "--confirm-database")
                throw new ProvisioningException("Usage: provision-demo|provision-admin --confirm-server SERVER --confirm-database DATABASE");

            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true)
                .AddUserSecrets(typeof(AccountProvisioning).Assembly, optional: true)
                .AddEnvironmentVariables().Build();
            // Passwords and the opt-in flag must come from secrets/environment, never appsettings or CLI arguments.
            var secrets = new ConfigurationBuilder()
                .AddUserSecrets(typeof(AccountProvisioning).Assembly, optional: true)
                .AddEnvironmentVariables().Build();
            var admin = args[0] == "provision-admin";
            var section = admin ? "Provisioning:Admin" : "Provisioning:Demo";
            if (!string.Equals(secrets[section + ":Enabled"], "true", StringComparison.OrdinalIgnoreCase))
                throw new ProvisioningException($"Explicit opt-in required: {section}:Enabled=true.");

            var connection = new SqlConnectionStringBuilder(config.GetConnectionString("DefaultConnection"));
            if (string.IsNullOrWhiteSpace(connection.InitialCatalog) ||
                !string.Equals(connection.InitialCatalog, args[4], StringComparison.Ordinal) ||
                !string.Equals(connection.DataSource, args[2], StringComparison.Ordinal) ||
                string.Equals(connection.InitialCatalog, "platformJobs", StringComparison.OrdinalIgnoreCase) ||
                !string.IsNullOrEmpty(connection.AttachDBFilename))
                throw new ProvisioningException("Database/server confirmation mismatch or forbidden database (platformJobs/attached file).");

            var accounts = admin
                ? new[] { new Account(secrets[section + ":Email"] ?? "", "Private System Administrator", "Password", null) }
                : new[] {
                    new Account("demo-seeker@example.invalid", "Demo Seeker", "SeekerPassword", null),
                    new Account("demo-owner@example.invalid", "Demo Owner", "OwnerPassword", "Owner"),
                    new Account("demo-hr@example.invalid", "Demo HR", "HrPassword", "HR"),
                    new Account("demo-recruiter@example.invalid", "Demo Recruiter", "RecruiterPassword", "Recruiter") };
            foreach (var account in accounts)
            {
                if (!MailAddress.TryCreate(account.Email, out var address) || address.Address != account.Email || account.Email.Length > 255 ||
                    (admin && account.Email.EndsWith("@example.invalid", StringComparison.OrdinalIgnoreCase)))
                    throw new ProvisioningException("Provide a valid private administrator email outside example.invalid.");
                var password = secrets[section + ":" + account.Key];
                if (string.IsNullOrWhiteSpace(password) || password.Length < 12 || !password.Any(char.IsUpper) ||
                    !password.Any(char.IsLower) || !password.Any(char.IsDigit) ||
                    !password.Any(ch => "!@#$%^&*()_+-=[]{}|;:',.<>/?".Contains(ch)))
                    throw new ProvisioningException($"Set {section}:{account.Key} to a strong password of at least 12 characters.");
            }

            var options = new DbContextOptionsBuilder<PlatformJobsContext>().UseSqlServer(connection.ConnectionString)
                .EnableSensitiveDataLogging(false).Options;
            await using var db = new PlatformJobsContext(options);
            await db.Database.OpenConnectionAsync();
            await using (var command = db.Database.GetDbConnection().CreateCommand())
            {
                command.CommandText = "SELECT DB_NAME()";
                if (!string.Equals((string?)await command.ExecuteScalarAsync(), args[4], StringComparison.Ordinal))
                    throw new ProvisioningException("Connected database does not match confirmation.");
            }
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var roles = await db.Roles.AsNoTracking().ToListAsync();
            int RoleId(string name, string scope)
            {
                var matches = roles.Where(r => r.RoleName == name && r.RoleScope == scope).ToArray();
                if (matches.Length != 1) throw new ProvisioningException($"Require exactly one {scope} role: {name}.");
                return matches[0].RoleId;
            }
            var systemRole = RoleId(admin ? "Admin" : "User", "System");
            int? companyId = null;
            if (!admin)
            {
                var companies = await db.Companies.AsNoTracking().Where(c => c.CompanyName == "Nawa Digital").ToListAsync();
                if (companies.Count != 1 || companies[0].CompanyName != "Nawa Digital" ||
                    companies[0].Email != "demo-company-1@example.invalid" || companies[0].CompanyStatus != "Active")
                    throw new ProvisioningException("Require exactly one Active Nawa Digital company with email demo-company-1@example.invalid.");
                companyId = companies[0].CompanyId;
            }
            var pending = new List<User>();
            var hasher = new PasswordHasher<User>();
            foreach (var account in accounts)
            {
                int? companyRole = account.CompanyRole == null ? null : RoleId(account.CompanyRole, "Company");
                var existing = await db.Users.AsNoTracking().Include(u => u.UserRoles).Include(u => u.CompanyUsers)
                    .SingleOrDefaultAsync(u => u.Email == account.Email);
                if (existing != null)
                {
                    if (!existing.IsActive || existing.DeactivatedAt != null || existing.Email != account.Email ||
                        existing.UserRoles.Count != 1 || existing.UserRoles.Single().RoleId != systemRole ||
                        existing.UserRoles.Single().RevokedAt != null ||
                        existing.CompanyUsers.Count != (companyRole.HasValue ? 1 : 0) ||
                        existing.CompanyUsers.Any(c => c.CompanyId != companyId || c.RoleId != companyRole))
                        throw new ProvisioningException("Existing account conflicts with expected active state, roles or company membership. No accounts changed.");
                    if (hasher.VerifyHashedPassword(existing, existing.PasswordHash, secrets[section + ":" + account.Key]!) == PasswordVerificationResult.Failed)
                        throw new ProvisioningException("Configured password does not match an existing account. No accounts changed.");
                    continue; // Accept SuccessRehashNeeded without updating the hash or resetting the password.
                }
                string nationalNumber;
                do { nationalNumber = "999" + RandomNumberGenerator.GetInt32(10000000, 100000000).ToString(); }
                while (pending.Any(u => u.NationalNumber == nationalNumber) || await db.Users.AnyAsync(u => u.NationalNumber == nationalNumber));
                var user = new User { Email = account.Email, FullName = account.Name, NationalNumber = nationalNumber,
                    NationalStatus = "Not Required", CreatedAt = DateTime.UtcNow, IsActive = true };
                user.UserProfile = new UserProfile { EmploymentStatus = "Not Set", CreatedAt = DateTime.UtcNow };
                user.PasswordHash = hasher.HashPassword(user, secrets[section + ":" + account.Key]!);
                user.UserRoles.Add(new UserRole { RoleId = systemRole, AssignedAt = DateTime.UtcNow });
                if (companyRole.HasValue)
                    user.CompanyUsers.Add(new CompanyUser { CompanyId = companyId!.Value, RoleId = companyRole.Value, CreatedAt = DateTime.UtcNow });
                pending.Add(user);
            }
            // All prerequisites/conflicts are checked before the first INSERT.
            db.Users.AddRange(pending);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            Console.WriteLine($"Provisioning complete: {pending.Count} created, {accounts.Length - pending.Count} unchanged. No credentials displayed.");
            return 0;
        }
        catch (ProvisioningException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        catch
        {
            // Database exceptions may contain row values; do not print them or inner exceptions.
            Console.Error.WriteLine("Provisioning failed. Inspect database prerequisites/configuration securely and check database state before retrying.");
            return 1;
        }
    }
}
