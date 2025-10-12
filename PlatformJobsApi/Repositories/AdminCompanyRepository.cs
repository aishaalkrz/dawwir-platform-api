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

            // Join لحساب المعدل وعدد التقييمات وعدد الوظائف
            var proj = q
                .Select(c => new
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
                    AvgRating = c.CompanyReviews.Any() ? c.CompanyReviews.Average(r => (double?)r.Rating) ?? 0 : 0,
                    ReviewsCount = c.CompanyReviews.Count()
                })
                .Select(x => new AdminCompanyListItemDto(
                    x.CompanyId, x.CompanyName, x.Industry,
                    x.AddressCity, x.AddressState, x.AddressCountry,
                    x.LogoUrl, x.CompanyStatus, x.JobsCount, Math.Round(x.AvgRating, 2), x.ReviewsCount
                ));

            var sortBy = req.Sort?.SortBy?.Trim() ?? "CompanyName";
            var desc = req.Sort?.IsDesc ?? false;

            proj = sortBy switch
            {
                "CompanyName" => desc ? proj.OrderByDescending(x => x.CompanyName) : proj.OrderBy(x => x.CompanyName),
                "CompanyStatus" => desc ? proj.OrderByDescending(x => x.CompanyStatus) : proj.OrderBy(x => x.CompanyStatus),
                "JobsCount" => desc ? proj.OrderByDescending(x => x.JobsCount) : proj.OrderBy(x => x.JobsCount),
                "AverageRating" => desc ? proj.OrderByDescending(x => x.AverageRating) : proj.OrderBy(x => x.AverageRating),
                _ => proj.OrderBy(x => x.CompanyName)
            };

            var (items, total) = await proj.ToPagedAsync(req.Pagination.PageNumber, req.Pagination.PageSize, ct);
            return new(items, total, req.Pagination.PageNumber, req.Pagination.PageSize);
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
                    c.CompanyReviews.Any() ? Math.Round(c.CompanyReviews.Average(r => (double?)r.Rating) ?? 0, 2) : 0,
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
            // ممكن تسجل السبب في جدول Audits أو Notifications حسب ما تحتاج
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }
}
