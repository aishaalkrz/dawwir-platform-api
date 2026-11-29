using PlatformJobsApi.Models;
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
            const string SYS = "SYSTEM";
            const string ADM = "ADMIN";

            // 1) قاعدة المستخدمين مع استبعاد مدير النظام عبر subquery (EF يترجمها EXISTS)
            var q = _db.Users.AsNoTracking()
                .Where(u => !_db.UserRoles.Any(ur =>
                    ur.UserId == u.UserId &&
                    ur.Role != null &&
                    ur.Role.RoleScope != null &&
                    ur.Role.RoleName != null &&
                    ur.Role.RoleScope.Trim().ToUpper() == SYS &&
                    ur.Role.RoleName.Trim().ToUpper() == ADM
                ));

            // 2) فلاتر التاريخ (UTC) مع نهاية حصرية
            DateTime? fromUtc = req.Filter?.CreatedAt?.From?.ToUniversalTime();
            DateTime? toUtc = req.Filter?.CreatedAt?.To?.ToUniversalTime();
            if (fromUtc.HasValue) q = q.Where(u => u.CreatedAt >= fromUtc.Value);
            if (toUtc.HasValue) q = q.Where(u => u.CreatedAt < toUtc.Value);

            // 3) بحث نصّي (اجعلها case-insensitive إن لزم)
            if (!string.IsNullOrWhiteSpace(req.Filter?.Search))
            {
                var s = req.Filter!.Search!.Trim();
                q = q.Where(u => u.FullName.Contains(s) || u.Email.Contains(s));
                // لو تريد تجاهل حالة الأحرف:
                // var s = req.Filter!.Search!.Trim().ToLower();
                // q = q.Where(u => u.FullName.ToLower().Contains(s) || u.Email.ToLower().Contains(s));
            }

            // 4) حالة التفعيل
            if (req.Filter?.IsActive is bool act)
                q = q.Where(u => u.IsActive == act);

            // 5) فرز
            var desc = string.Equals(req.Sort?.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
            q = req.Sort?.SortBy switch
            {
                "CreatedAt" => (desc ? q.OrderByDescending(x => x.CreatedAt) : q.OrderBy(x => x.CreatedAt)),
                "FullName" => (desc ? q.OrderByDescending(x => x.FullName) : q.OrderBy(x => x.FullName)),
                "Email" => (desc ? q.OrderByDescending(x => x.Email) : q.OrderBy(x => x.Email)),
                _ => q.OrderByDescending(x => x.CreatedAt)
            };

            // 6) عدّ وترقيم
            var total = await q.CountAsync(ct);
            var pageNumber = Math.Max(1, req.Pagination.PageNumber);
            var pageSize = Math.Clamp(req.Pagination.PageSize, 1, 200);
            var skip = (pageNumber - 1) * pageSize;

            // 7) إسقاط إلى DTO مع صورة الحساب:
            //    - نحاول Avatar من UserProfile
            //    - لو فاضي، ناخذ أول LogoUrl لشركة مرتبط بها المستخدم (CompanyUsers)
            var items = await q.Skip(skip).Take(pageSize)
                .Select(u => new AdminUserListItemDto(
                    u.UserId,
                    u.FullName,
                    u.Email,
                    u.IsActive,
                    u.CreatedAt,
                    u.NationalStatus,
                    // avatarUrl (آخر وسيط) — بدون named arg
                    (u.UserProfile != null && u.UserProfile.ProfilePhoto != null && u.UserProfile.ProfilePhoto != ""
                        ? u.UserProfile.ProfilePhoto
                        : _db.CompanyUsers
                            .Where(cu => cu.UserId == u.UserId)
                            .Select(cu => cu.Company.LogoUrl)
                            .FirstOrDefault()
                    ) ?? string.Empty
                ))
                .ToListAsync(ct);



            return new PagedResult<AdminUserListItemDto>(items, total, pageNumber, pageSize);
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

        public async Task<bool> ActivateAsync(int userId, CancellationToken ct, int? actorUserId = null)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.UserId == userId, ct);
            if (u is null) return false;
            u.IsActive = true;
            u.DeactivatedAt = null;
            u.DeactivateReason = null;
            _db.UsersAudits.Add(new UsersAudit
            {
                UserId = actorUserId,
                Action = $"Activate Account (By Admin) -> TargetUserId={userId}",
                OccurredAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> DeactivateAsync(int userId, string? reason, CancellationToken ct, int? actorUserId = null)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.UserId == userId, ct);
            if (u is null) return false;
            u.IsActive = false;
            u.DeactivatedAt = DateTime.UtcNow;
            u.DeactivateReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
            _db.UsersAudits.Add(new UsersAudit
            {
                UserId = actorUserId,
                Action = $"Deactivate Account (By Admin) -> TargetUserId={userId}",
                OccurredAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> HardDeleteAsync(int userId, CancellationToken ct, int? actorUserId = null)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.UserId == userId, ct);
            if (u is null) return false;
            _db.Users.Remove(u);
            _db.UsersAudits.Add(new UsersAudit
            {
                UserId = actorUserId == userId ? null : actorUserId,
                Action = $"Hard Delete Account (By Admin) -> TargetUserId={userId}",
                OccurredAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }
}
