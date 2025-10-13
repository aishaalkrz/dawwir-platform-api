using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class AdminCompanyRepository : IAdminCompanyRepository
    {
        private readonly PlatformJobsContext _db;
        public AdminCompanyRepository(PlatformJobsContext db) => _db = db;

        public async Task<PagedResult<AdminCompanyListItemDto>> GetCompaniesAsync(AdminCompanyListRequest req, CancellationToken ct)
        {
            // ========== 1) فلترة الأساس ==========
            var q = _db.Companies.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(req.Filter?.Search))
            {
                var s = req.Filter!.Search.Trim();
                q = q.Where(c => c.CompanyName.Contains(s) || (c.Industry ?? "").Contains(s));
            }

            if (!string.IsNullOrWhiteSpace(req.Filter?.CompanyStatus))
                q = q.Where(c => c.CompanyStatus == req.Filter!.CompanyStatus);

            if (!string.IsNullOrWhiteSpace(req.Filter?.Country))
                q = q.Where(c => c.AddressCountry == req.Filter!.Country);

            // ========== 2) إسقاط إلى شكل قابل للترجمة بالكامل ==========
            // لا نستخدم Math.Round هنا (نرند بعد الجلب)
            var proj = q.Select(c => new
            {
                c.CompanyId,
                c.CompanyName,
                c.Industry,
                c.AddressCity,
                c.AddressState,
                c.AddressCountry,
                c.LogoUrl,
                c.CompanyStatus,
                JobsCount = c.Jobs.Count(),
                AvgRatingRaw = c.CompanyReviews.Select(r => (double?)r.Rating).Average() ?? 0.0, // قابل للترجمة
                ReviewsCount = c.CompanyReviews.Count()
            });

            // ========== 3) فرز آمن (يعتمد على sortDir من الفرونت) ==========
            var sortBy = (req.Sort?.SortBy ?? "CompanyName").Trim();
            var desc = string.Equals(req.Sort?.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

            proj = sortBy switch
            {
                "CompanyName" => desc ? proj.OrderByDescending(x => x.CompanyName) : proj.OrderBy(x => x.CompanyName),
                "Industry" => desc ? proj.OrderByDescending(x => x.Industry) : proj.OrderBy(x => x.Industry),
                "Country" => desc ? proj.OrderByDescending(x => x.AddressCountry) : proj.OrderBy(x => x.AddressCountry),
                "JobsCount" => desc ? proj.OrderByDescending(x => x.JobsCount) : proj.OrderBy(x => x.JobsCount),
                "AverageRating" => desc ? proj.OrderByDescending(x => x.AvgRatingRaw) : proj.OrderBy(x => x.AvgRatingRaw),
                "CompanyStatus" => desc ? proj.OrderByDescending(x => x.CompanyStatus) : proj.OrderBy(x => x.CompanyStatus),
                _ => proj.OrderBy(x => x.CompanyName)
            };

            // ========== 4) ترقيم ==========
            var pageNumber = Math.Max(1, req.Pagination.PageNumber);
            var pageSize = Math.Clamp(req.Pagination.PageSize, 1, 200);
            var skip = (pageNumber - 1) * pageSize;

            var total = await proj.CountAsync(ct);

            var rows = await proj
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync(ct);

            // ========== 5) تحويل إلى DTO + تدوير المعدّل بعد الجلب ==========
            var items = rows.Select(x => new AdminCompanyListItemDto(
        CompanyId: x.CompanyId,
        CompanyName: x.CompanyName,
        Industry: x.Industry,
        City: x.AddressCity,
        State: x.AddressState,
        Country: x.AddressCountry,
        LogoUrl: x.LogoUrl,
        CompanyStatus: x.CompanyStatus,
        JobsCount: x.JobsCount,
        AverageRating: Math.Round(x.AvgRatingRaw, 2),
        ReviewsCount: x.ReviewsCount
    )).ToList();


            return new PagedResult<AdminCompanyListItemDto>(items, total, pageNumber, pageSize);
        }

        public async Task<AdminCompanyDetailDto?> GetCompanyAsync(int companyId, CancellationToken ct)
        {
            return await _db.Companies
                .AsNoTracking()
                .Where(c => c.CompanyId == companyId)
                .Select(c => new AdminCompanyDetailDto(
                    c.CompanyId, c.CompanyName, c.Industry, c.Description, c.Website, c.Email, c.Phone,
                    c.AddressCity, c.AddressState, c.AddressCountry, c.LogoUrl, c.SizeRange, c.FoundedYear,
                    c.CompanyStatus,
                    c.CompanyReviews.Any() ? Math.Round(c.CompanyReviews.Select(r => (double?)r.Rating).Average() ?? 0.0, 2) : 0.0,
                    c.CompanyReviews.Count(),
                    c.CompanyUsers.Select(m => new AdminCompanyMemberDto(
                        m.UserId, m.User.FullName, m.User.Email, m.Role.RoleName
                    )).ToList()
                ))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<bool> SetStatusAsync(int companyId, string companyStatus, string? reason, CancellationToken ct)
        {
            var c = await _db.Companies.FirstOrDefaultAsync(x => x.CompanyId == companyId, ct);
            if (c is null) return false;
            c.CompanyStatus = companyStatus;
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }
}
