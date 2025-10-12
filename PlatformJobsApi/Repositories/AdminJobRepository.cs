using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class AdminJobRepository : IAdminJobRepository
    {
        private readonly PlatformJobsContext _db;
        public AdminJobRepository(PlatformJobsContext db) => _db = db;

        public async Task<PagedResult<AdminJobListItemDto>> GetJobsAsync(AdminJobListRequest req, CancellationToken ct)
        {
            var q = _db.Jobs
                .AsNoTracking()
                .Include(j => j.Company)
                .AsQueryable();

            // ===== Filters =====
            if (!string.IsNullOrWhiteSpace(req.Filter?.Search))
            {
                var s = req.Filter!.Search.Trim();
                q = q.Where(j => j.Title.Contains(s) || j.Company.CompanyName.Contains(s));
            }

            if (!string.IsNullOrWhiteSpace(req.Filter?.Status))
                q = q.Where(j => j.JobStatus == req.Filter!.Status);

            if (req.Filter?.IsRemote is not null)
                q = q.Where(j => j.IsRemote == req.Filter!.IsRemote);

            if (!string.IsNullOrWhiteSpace(req.Filter?.Country))
                q = q.Where(j => j.LocationCountry == req.Filter!.Country);

            if (req.Filter?.PostedAt is not null)
            {
                DateTime? fromUtc = req.Filter.PostedAt!.From.HasValue
                    ? DateTime.SpecifyKind(req.Filter.PostedAt!.From.Value, DateTimeKind.Utc)
                    : (DateTime?)null;

                DateTime? toExUtc = req.Filter.PostedAt!.To.HasValue
                    ? DateTime.SpecifyKind(req.Filter.PostedAt!.To.Value, DateTimeKind.Utc)
                    : (DateTime?)null;

                if (fromUtc.HasValue) q = q.Where(j => j.PostedAt >= fromUtc.Value);
                if (toExUtc.HasValue) q = q.Where(j => j.PostedAt < toExUtc.Value); // نهاية حصرية
            }

            // ===== Projection =====
            var proj = q.Select(j => new AdminJobListItemDto(
                j.JobId, j.CompanyId, j.Company.CompanyName, j.Title, j.JobStatus, j.JobType,
                j.ExperienceLevel, j.IsRemote, j.LocationCity, j.LocationState, j.LocationCountry,
                j.PostedAt, j.JobDeadline, j.SalaryMin, j.SalaryMax, j.Orders.Count
            ));

            // ===== Sorting =====
            var sortBy = req.Sort?.SortBy?.Trim() ?? "PostedAt";
            var desc = req.Sort?.IsDesc ?? true;

            proj = sortBy switch
            {
                "CompanyName" => (desc ? proj.OrderByDescending(x => x.CompanyName) : proj.OrderBy(x => x.CompanyName)),
                "Title" => (desc ? proj.OrderByDescending(x => x.Title) : proj.OrderBy(x => x.Title)),
                "PostedAt" => (desc ? proj.OrderByDescending(x => x.PostedAt) : proj.OrderBy(x => x.PostedAt)),
                "OrdersCount" => (desc ? proj.OrderByDescending(x => x.OrdersCount) : proj.OrderBy(x => x.OrdersCount)),
                _ => proj.OrderByDescending(x => x.PostedAt)
            };

            // ===== Paging =====
            var (items, total) = await proj.ToPagedAsync(req.Pagination.PageNumber, req.Pagination.PageSize, ct);
            return new(items, total, req.Pagination.PageNumber, req.Pagination.PageSize);
        }

        public async Task<AdminJobDetailDto?> GetJobAsync(int jobId, int companyId, CancellationToken ct)
        {
            return await _db.Jobs
                .AsNoTracking()
                .Include(j => j.Company)
                .Include(j => j.JobSkills).ThenInclude(js => js.Skill)
                .Where(j => j.JobId == jobId && j.CompanyId == companyId)
                .Select(j => new AdminJobDetailDto(
                    j.JobId, j.CompanyId, j.Company.CompanyName, j.Title, j.JobStatus, j.JobType,
                    j.ExperienceLevel, j.IsRemote, j.LocationCity, j.LocationState, j.LocationCountry,
                    j.PostedAt, j.JobDeadline, j.SalaryMin, j.SalaryMax, j.Description, j.Benefits,
                    j.Categories.Select(c => c.CategoryName).ToList(),
                    j.JobSkills.Select(s => new AdminJobSkillDto(s.SkillId, s.Skill.SkillName, s.RequiredProficiency, s.IsMandatory)).ToList()
                ))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<bool> SetStatusAsync(int jobId, int companyId, string status, CancellationToken ct)
        {
            var j = await _db.Jobs.FirstOrDefaultAsync(x => x.JobId == jobId && x.CompanyId == companyId, ct);
            if (j is null) return false;
            j.JobStatus = status;
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }
}
