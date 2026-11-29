using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;

namespace PlatformJobsApi.Services.Auth;

// Runs after cryptographic JWT validation, before any request is authorized.
public sealed class AccountTokenValidator(PlatformJobsContext db)
{
    public const string StampClaim = "security_stamp";

    public async Task ValidateAsync(TokenValidatedContext context)
    {
        try
        {
            if (context.Principal?.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
            { context.Fail("Invalid account identity."); return; }
            var ids = identity.FindAll(ClaimTypes.NameIdentifier).ToArray();
            var subjects = identity.FindAll("sub").ToArray();
            var stamps = identity.FindAll(StampClaim).ToArray();
            if (ids.Length != 1 || subjects.Length != 1 || stamps.Length != 1 || ids[0].Value != subjects[0].Value ||
                !int.TryParse(ids[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId) || userId <= 0 ||
                !Guid.TryParse(stamps[0].Value, out var stamp) || stamp == Guid.Empty)
            { context.Fail("Invalid account identity."); return; }

            var cancellation = context.HttpContext.RequestAborted;
            var account = await db.Users.AsNoTracking().Where(u => u.UserId == userId)
                .Select(u => new { u.IsActive, u.SecurityStamp }).SingleOrDefaultAsync(cancellation);
            if (account == null || !account.IsActive || account.SecurityStamp != stamp)
            { context.Fail("Account session is no longer valid."); return; }

            // Scope comes from the appropriate relation, never from an embedded token claim.
            var systemRoles = await db.UserRoles.AsNoTracking()
                .Where(r => r.UserId == userId && r.RevokedAt == null && r.Role.RoleScope == "System")
                .Select(r => r.Role.RoleName).Distinct().ToArrayAsync(cancellation);
            var companyRoles = await db.CompanyUsers.AsNoTracking()
                .Where(r => r.UserId == userId && r.Role.RoleScope == "Company")
                .Select(r => new { r.CompanyId, r.Role.RoleName }).Distinct().ToArrayAsync(cancellation);

            foreach (var claim in identity.Claims.Where(c => c.Type == identity.RoleClaimType ||
                c.Type is ClaimTypes.Role or "role" or "roles" or "company_member_ids" or "company_manager_ids" or "company_ids").ToArray())
                identity.RemoveClaim(claim);
            foreach (var name in systemRoles) identity.AddClaim(new Claim(ClaimTypes.Role, $"system:{name}"));
            foreach (var role in companyRoles) identity.AddClaim(new Claim(ClaimTypes.Role, $"company:{role.CompanyId}:{role.RoleName}"));
            var members = companyRoles.Select(r => r.CompanyId).Distinct().Order().ToArray();
            var managers = companyRoles.Where(r => r.RoleName is "Owner" or "HR" or "Recruiter")
                .Select(r => r.CompanyId).Distinct().Order().ToArray();
            if (members.Length > 0) identity.AddClaim(new Claim("company_member_ids", string.Join(",", members)));
            if (managers.Length > 0) identity.AddClaim(new Claim("company_manager_ids", string.Join(",", managers)));
        }
        catch
        {
            // Database/cancellation failures must never authorize cached/token-only permissions.
            // Do not include SQL details, token values or account data in the public failure.
            context.Fail("Account security state could not be verified.");
        }
    }
}
