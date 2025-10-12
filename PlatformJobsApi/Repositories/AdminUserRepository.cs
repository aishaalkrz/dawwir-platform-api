using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class AdminUserRepository : IAdminUserRepository
    {
        private readonly PlatformJobsContext _db;
        public AdminUserRepository(PlatformJobsContext db) => _db = db;

        // IAdminUserRepository.GetUsersAsync
        public async Task<PagedResult<AdminUserListItemDto>> GetUsersAsync(AdminUserListRequest req, CancellationToken ct)
        {
            var q = _db.Users.AsNoTracking();

            // Date range (UTC + نهاية حصرية)
            DateTime? fromUtc = req.Filter?.CreatedAt?.From?.ToUniversalTime();
            DateTime? toUtc = req.Filter?.CreatedAt?.To?.ToUniversalTime();
            if (fromUtc.HasValue) q = q.Where(u => u.CreatedAt >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(u => u.CreatedAt < toUtc.Value); // < وليس <=

            if (!string.IsNullOrWhiteSpace(req.Filter?.Search))
            {
                var s = req.Filter.Search.Trim();
                q = q.Where(u => u.FullName.Contains(s) || u.Email.Contains(s));
            }
            if (req.Filter?.IsActive is bool act) q = q.Where(u => u.IsActive == act);

            var desc = string.Equals(req.Sort?.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
            q = req.Sort?.SortBy switch
            {
                "CreatedAt" => (desc ? q.OrderByDescending(x => x.CreatedAt) : q.OrderBy(x => x.CreatedAt)),
                "FullName" => (desc ? q.OrderByDescending(x => x.FullName) : q.OrderBy(x => x.FullName)),
                "Email" => (desc ? q.OrderByDescending(x => x.Email) : q.OrderBy(x => x.Email)),
                _ => q.OrderByDescending(x => x.CreatedAt)
            };

            var total = await q.CountAsync(ct);
            var items = await q.Skip(Math.Max(0, (req.Pagination.PageNumber - 1) * req.Pagination.PageSize))
                               .Take(Math.Clamp(req.Pagination.PageSize, 1, 200))
                               .Select(u => new AdminUserListItemDto(
                                   u.UserId, u.FullName, u.Email, u.IsActive, u.CreatedAt, u.NationalStatus))
                               .ToListAsync(ct);

            return new PagedResult<AdminUserListItemDto>(items, total, req.Pagination.PageNumber, req.Pagination.PageSize);
        }

        public async Task<AdminUserDetailDto?> GetUserAsync(int userId, CancellationToken ct)
        {
            return await _db.Users
                .AsNoTracking()
                .Include(u => u.UserProfile)
                .Where(u => u.UserId == userId)
                .Select(u => new AdminUserDetailDto(
                    u.UserId, u.FullName, u.Email, u.IsActive, u.CreatedAt,
                    u.NationalNumber, u.NationalStatus, u.DeactivatedAt, u.DeactivateReason,
                    u.UserProfile!.AddressCity, u.UserProfile!.AddressState, u.UserProfile!.AddressCountry,
                    u.UserProfile!.LinkedinUrl, u.UserProfile!.GithubUrl, u.UserProfile!.SalaryMin
                ))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<bool> ActivateAsync(int userId, CancellationToken ct)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.UserId == userId, ct);
            if (u is null) return false;
            u.IsActive = true;
            u.DeactivatedAt = null;
            u.DeactivateReason = null;
            await _db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> DeactivateAsync(int userId, string? reason, CancellationToken ct)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.UserId == userId, ct);
            if (u is null) return false;
            u.IsActive = false;
            u.DeactivatedAt = DateTime.UtcNow;
            u.DeactivateReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            await _db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> HardDeleteAsync(int userId, CancellationToken ct)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.UserId == userId, ct);
            if (u is null) return false;
            _db.Users.Remove(u);
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }
}
