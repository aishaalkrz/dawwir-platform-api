using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;

namespace PlatformJobsApi.Services.Files;

public sealed class ProfileAccess(PlatformJobsContext db)
{
    public Task<bool> IsActiveAsync(int userId) => db.Users.AnyAsync(u => u.UserId == userId && u.IsActive);

    // Preserve the verified Owner workflow. HR/Recruiter permissions are a separate feature.
    public Task<bool> ManagesApplicationAsync(int actorId, int applicantId, string? resume = null) =>
        db.Orders.AnyAsync(o => o.UserId == applicantId && (resume == null || o.ResumePath == resume) &&
            db.CompanyUsers.Any(c => c.UserId == actorId && c.CompanyId == o.CompanyId &&
                c.Role.RoleScope == "Company" && c.Role.RoleName == "Owner"));

    public async Task<bool> CanReadPrivateProfileAsync(int actorId, int userId) =>
        await IsActiveAsync(actorId) && (actorId == userId || await ManagesApplicationAsync(actorId, userId));

    public async Task<bool> CanDownloadAsync(int actorId, int ownerId, string reference)
    {
        if (!await IsActiveAsync(actorId)) return false;
        if (actorId == ownerId) return true;
        if (await ManagesApplicationAsync(actorId, ownerId, reference)) return true;
        return await db.UserProfiles.AnyAsync(p => p.UserId == ownerId && p.ResumePath == reference) &&
            await ManagesApplicationAsync(actorId, ownerId);
    }
}
