using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class AdminReviewRepository : IAdminReviewRepository
    {
        private readonly PlatformJobsContext _db;
        public AdminReviewRepository(PlatformJobsContext db) => _db = db;

        public async Task<PagedResult<AdminReviewListItemDto>> GetReviewsAsync(AdminReviewListRequest req, CancellationToken ct)
        {
            var q = _db.CompanyReviews.AsNoTracking()
                .Include(r => r.Company)
                .Include(r => r.User)
                .AsQueryable();

            if (req.Filter?.CompanyId is not null)
                q = q.Where(r => r.CompanyId == req.Filter!.CompanyId);
            if (req.Filter?.MinRating is not null)
                q = q.Where(r => r.Rating >= req.Filter!.MinRating);
            if (req.Filter?.CreatedAt is not null)
                q = q.ApplyDateRange(r => r.CreatedAt, req.Filter!.CreatedAt!.From, req.Filter!.CreatedAt!.To);

            var proj = q.Select(r => new AdminReviewListItemDto(
                r.ReviewId, r.CompanyId, r.Company.CompanyName,
                r.UserId, r.User.FullName, r.Rating ?? 0, r.ReviewText, r.CreatedAt
            ));

            var sortBy = req.Sort?.SortBy?.Trim() ?? "CreatedAt";
            var desc = req.Sort?.IsDesc ?? true;

            proj = sortBy switch
            {
                "CompanyName" => desc ? proj.OrderByDescending(x => x.CompanyName) : proj.OrderBy(x => x.CompanyName),
                "Rating" => desc ? proj.OrderByDescending(x => x.Rating) : proj.OrderBy(x => x.Rating),
                "CreatedAt" => desc ? proj.OrderByDescending(x => x.CreatedAt) : proj.OrderBy(x => x.CreatedAt),
                _ => proj.OrderByDescending(x => x.CreatedAt)
            };

            var (items, total) = await proj.ToPagedAsync(req.Pagination.PageNumber, req.Pagination.PageSize, ct);
            return new(items, total, req.Pagination.PageNumber, req.Pagination.PageSize);
        }
    }
}
