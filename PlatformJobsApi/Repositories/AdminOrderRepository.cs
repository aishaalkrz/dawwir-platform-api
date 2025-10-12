using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class AdminOrderRepository : IAdminOrderRepository
    {
        private readonly PlatformJobsContext _db;
        public AdminOrderRepository(PlatformJobsContext db) => _db = db;

        public async Task<PagedResult<AdminOrderListItemDto>> GetOrdersAsync(AdminOrderListRequest req, CancellationToken ct)
        {
            var q = _db.Orders
                .AsNoTracking()
                .Include(o => o.Job).ThenInclude(j => j.Company)
                .Include(o => o.User)
                .AsQueryable();

            // ===== Filters =====
            if (!string.IsNullOrWhiteSpace(req.Filter?.Status))
                q = q.Where(o => o.OrderStatus == req.Filter!.Status);

            if (req.Filter?.CompanyId is not null)
                q = q.Where(o => o.CompanyId == req.Filter!.CompanyId);

            if (req.Filter?.JobId is not null)
                q = q.Where(o => o.JobId == req.Filter!.JobId);

            if (req.Filter?.SubmittedAt is not null)
            {
                DateTimeOffset? fromUtc = req.Filter.SubmittedAt!.From.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(req.Filter.SubmittedAt!.From.Value, DateTimeKind.Utc))
                    : (DateTimeOffset?)null;

                DateTimeOffset? toExUtc = req.Filter.SubmittedAt!.To.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(req.Filter.SubmittedAt!.To.Value, DateTimeKind.Utc))
                    : (DateTimeOffset?)null;

                if (fromUtc.HasValue) q = q.Where(o => o.SubmittedAt >= fromUtc.Value);
                if (toExUtc.HasValue) q = q.Where(o => o.SubmittedAt < toExUtc.Value); // نهاية حصرية
            }

            // ===== Projection =====
            var proj = q.Select(o => new AdminOrderListItemDto(
                o.OrderId, o.JobId, o.CompanyId, o.Job.Company.CompanyName, o.Job.Title,
                o.UserId, o.User.FullName, o.User.Email, o.OrderStatus, o.SubmittedAt
            ));

            // ===== Sorting =====
            var sortBy = req.Sort?.SortBy?.Trim() ?? "SubmittedAt";
            var desc = req.Sort?.IsDesc ?? true;

            proj = sortBy switch
            {
                "CompanyName" => (desc ? proj.OrderByDescending(x => x.CompanyName) : proj.OrderBy(x => x.CompanyName)),
                "JobTitle" => (desc ? proj.OrderByDescending(x => x.JobTitle) : proj.OrderBy(x => x.JobTitle)),
                "SubmittedAt" => (desc ? proj.OrderByDescending(x => x.SubmittedAt) : proj.OrderBy(x => x.SubmittedAt)),
                "OrderStatus" => (desc ? proj.OrderByDescending(x => x.OrderStatus) : proj.OrderBy(x => x.OrderStatus)),
                _ => proj.OrderByDescending(x => x.SubmittedAt)
            };

            // ===== Paging =====
            var (items, total) = await proj.ToPagedAsync(req.Pagination.PageNumber, req.Pagination.PageSize, ct);
            return new(items, total, req.Pagination.PageNumber, req.Pagination.PageSize);
        }

        public async Task<AdminOrderDetailDto?> GetOrderAsync(int orderId, CancellationToken ct)
        {
            return await _db.Orders
                .AsNoTracking()
                .Include(o => o.Job).ThenInclude(j => j.Company)
                .Include(o => o.User)
                .Where(o => o.OrderId == orderId)
                .Select(o => new AdminOrderDetailDto(
                    o.OrderId, o.JobId, o.CompanyId, o.Job.Company.CompanyName, o.Job.Title,
                    o.UserId, o.User.FullName, o.User.Email, o.OrderStatus, o.SubmittedAt,
                    o.ResumePath, o.CoverLetter, o.InterviewAt, o.Note, o.HiredAt, o.HiredForJobId
                ))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<bool> SetStatusAsync(int orderId, string status, CancellationToken ct)
        {
            var o = await _db.Orders.FirstOrDefaultAsync(x => x.OrderId == orderId, ct);
            if (o is null) return false;
            o.OrderStatus = status;
            await _db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> ScheduleInterviewAsync(int orderId, DateTimeOffset at, string? note, CancellationToken ct)
        {
            var o = await _db.Orders.FirstOrDefaultAsync(x => x.OrderId == orderId, ct);
            if (o is null) return false;
            o.InterviewAt = at;
            o.Note = string.IsNullOrWhiteSpace(note) ? o.Note : note;
            await _db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> MarkHiredAsync(int orderId, DateTimeOffset hiredAt, int hiredForJobId, CancellationToken ct)
        {
            var o = await _db.Orders.FirstOrDefaultAsync(x => x.OrderId == orderId, ct);
            if (o is null) return false;
            o.HiredAt = hiredAt;
            o.HiredForJobId = hiredForJobId;
            o.OrderStatus = "hired";
            await _db.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> RejectAsync(int orderId, string? note, CancellationToken ct)
        {
            var o = await _db.Orders.FirstOrDefaultAsync(x => x.OrderId == orderId, ct);
            if (o is null) return false;
            o.OrderStatus = "rejected";
            o.Note = string.IsNullOrWhiteSpace(note) ? o.Note : note;
            await _db.SaveChangesAsync(ct);
            return true;
        }
    }

}
