using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly PlatformJobsContext _db;
    public OrderRepository(PlatformJobsContext db) => _db = db;

    // -------- إنشاء --------
    public async Task<Order> AddOrderUniqueAsync(int userId, int jobId, string? resumePath, string? coverLetter)
    {
        var existing = await _db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.UserId == userId && o.JobId == jobId);

        if (existing != null) return existing;

        var job = await _db.Jobs
            .AsNoTracking()
            .Select(j => new { j.JobId, j.CompanyId })
            .FirstOrDefaultAsync(j => j.JobId == jobId)
            ?? throw new InvalidOperationException("Job not found.");

        var order = new Order
        {
            UserId = userId,
            JobId = job.JobId,
            CompanyId = job.CompanyId,
            ResumePath = resumePath,
            CoverLetter = coverLetter,                
            SubmittedAt = DateTimeOffset.UtcNow,
            OrderStatus = OrderStatuses.Submitted     
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        return order;
    }

    // -------- قراءة --------
    public Task<Order?> GetOrderByIdAsync(int orderId) =>
        _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);

    public Task<Order?> GetOrderWithDetailsByIdAsync(int orderId) =>
        _db.Orders
           .Include(o => o.Job)
           .Include(o => o.User)
           .Include(o => o.HiredForJob)
           .FirstOrDefaultAsync(o => o.OrderId == orderId);

    public Task<List<Order>> GetOrdersByJobIdAsync(int jobId) =>
        _db.Orders.Where(o => o.JobId == jobId)
                  .OrderByDescending(o => o.SubmittedAt)
                  .ToListAsync();

    public Task<List<Order>> GetOrdersByJobAsync(int jobId, int companyId) =>
        _db.Orders.Where(o => o.JobId == jobId && o.CompanyId == companyId)
                  .OrderByDescending(o => o.SubmittedAt)
                  .ToListAsync();

    public Task<List<Order>> GetOrdersByCompanyIdAsync(int companyId) =>
        _db.Orders.Where(o => o.CompanyId == companyId)
                  .OrderByDescending(o => o.SubmittedAt)
                  .ToListAsync();

    public Task<List<Order>> GetOrdersByApplicantIdAsync(int userId) =>
        _db.Orders.Where(o => o.UserId == userId)
                  .OrderByDescending(o => o.SubmittedAt)
                  .ToListAsync();

    public Task<IEnumerable<Order>> GetOrdersByUserIdAsync(int userId) =>
        Task.FromResult<IEnumerable<Order>>(
            _db.Orders.AsNoTracking()
                      .Where(o => o.UserId == userId)
                      .OrderByDescending(o => o.SubmittedAt)
                      .AsEnumerable());

    // -------- إسقاطات DTO --------
    public async Task<OrderDetailDto?> GetOrderDetailDtoByIdAsync(int orderId, int actorUserId)
    {
        return await _db.Orders
            .Where(o => o.OrderId == orderId &&
                _db.Users.Any(u => u.UserId == actorUserId && u.IsActive) &&
                (o.UserId == actorUserId || _db.CompanyUsers.Any(c => c.UserId == actorUserId &&
                    c.CompanyId == o.CompanyId && c.Role.RoleScope == "Company" &&
                    (c.Role.RoleName == "Owner" || c.Role.RoleName == "HR" || c.Role.RoleName == "Recruiter"))))
            .Select(o => new OrderDetailDto
            {
                OrderId = o.OrderId,
                JobId = o.JobId,
                CompanyId = o.CompanyId,
                UserId = o.UserId,
                ResumePath = o.ResumePath,
                SubmittedAt = o.SubmittedAt,
                OrderStatus = o.OrderStatus,
                CoverLetter = o.CoverLetter,
                InterviewAt = o.InterviewAt,
                Note = o.UserId == actorUserId ? null : o.Note,
                HiredAt = o.HiredAt,
                HiredForJobId = o.HiredForJobId,
                JobTitle = o.Job.Title,
                ApplicantFullName = o.User.FullName,  
            })
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }

    public Task<List<OrderSummaryDto>> GetUserOrderSummariesAsync(int userId) =>
       _db.Orders
         .Where(o => o.UserId == userId)
         .OrderByDescending(o => o.SubmittedAt)
         .Select(o => new OrderSummaryDto
         {
             OrderId = o.OrderId,
             JobId = o.JobId,
             UserId = o.UserId,
             JobTitle = o.Job.Title,
             CoverLetter = o.CoverLetter,
             ApplicantFullName = o.User.FullName ?? "",
             ResumePath = o.ResumePath,
             SubmittedAt = o.SubmittedAt,
             OrderStatus = o.OrderStatus
         })
         .AsNoTracking()
         .ToListAsync();

    public Task<List<OrderSummaryDto>> GetCompanyOrderSummariesAsync(int companyId, string? status = null) =>
        _db.Orders
          .AsNoTracking()
          .Where(o => o.CompanyId == companyId && (status == null || o.OrderStatus == status))
          .OrderByDescending(o => o.SubmittedAt)
          .Select(o => new OrderSummaryDto
          {
              OrderId = o.OrderId,
              JobId = o.JobId,
              UserId = o.UserId,
              JobTitle = o.Job.Title,
              ApplicantFullName = o.User.FullName ?? "",
              ResumePath = o.ResumePath,
              CoverLetter = o.CoverLetter,
              SubmittedAt = o.SubmittedAt,
              OrderStatus = o.OrderStatus
          })
          .ToListAsync();


    // -------- تحديثات عامة --------
    public async Task UpdateOrderStatusAsync(Order order)
    {
        // يتوقع أن الحقل OrderStatus تم تغييره من الخارج
        _db.Orders.Attach(order);
        _db.Entry(order).Property(o => o.OrderStatus).IsModified = true;
        await _db.SaveChangesAsync();
    }

    public async Task<bool> UpdateNoteAsync(int orderId, string? note)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
        if (order == null) return false;
        order.Note = note;
        await _db.SaveChangesAsync();
        return true;
    }

    // -------- سير العمل: مقابلة/توظيف/رفض --------
    public async Task<bool> ScheduleInterviewAsync(int orderId, DateTimeOffset interviewAt, string? note = null)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
        if (order == null) return false;

        order.InterviewAt = interviewAt;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = "Interview";
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> MarkHiredAsync(int orderId, int hiredForJobId, string? note = null)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
        if (order == null) return false;

        // التحقق أن الوظيفة موجودة وتنتمي لنفس الشركة (اختياري لأن FK على job_id فقط هنا)
        var job = await _db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.JobId == hiredForJobId);
        if (job == null) throw new InvalidOperationException("Hired job not found.");

        order.HiredForJobId = hiredForJobId;
        order.HiredAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = "Hired";
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> MarkRejectedAsync(int orderId, string? note = null)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
        if (order == null) return false;

        order.OrderStatus = "Rejected";
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        await _db.SaveChangesAsync();
        return true;
    }

    // -------- حذف --------
    public async Task<bool> DeleteOrderAsync(int userId, int orderId)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);
        if (order == null) return false;

        _db.Orders.Remove(order);
        await _db.SaveChangesAsync();
        return true;
    }

    // -------- تحقّقات --------
    public Task<bool> HasAppliedAsync(int userId, int jobId) =>
        _db.Orders.AnyAsync(o => o.UserId == userId && o.JobId == jobId);

    public Task<Order?> GetByUserAndJobAsync(int userId, int jobId) =>
        _db.Orders.FirstOrDefaultAsync(o => o.UserId == userId && o.JobId == jobId);

    public Task<List<int>> GetAppliedJobIdsAsync(int userId) =>
        _db.Orders.Where(o => o.UserId == userId)
                  .Select(o => o.JobId)
                  .Distinct()
                  .ToListAsync();
}
