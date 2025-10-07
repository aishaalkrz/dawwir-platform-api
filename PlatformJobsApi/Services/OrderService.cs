using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepo;
    private readonly PlatformJobsContext _db;

    private readonly INotificationService _notificationService;

    public OrderService(IOrderRepository orderRepo, PlatformJobsContext db, INotificationService notificationService)
    {
        _orderRepo = orderRepo;
        _db = db;
        _notificationService = notificationService;
    }

    // 1) تقديم طلب من مستخدم
    public async Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto)
    {
        // يمنع التكرار بحسب (UserId, JobId)
        if (await _orderRepo.HasAppliedAsync(userId, dto.JobId))
            throw new InvalidOperationException("ALREADY_APPLIED");

        var created = await _orderRepo.AddOrderUniqueAsync(userId, dto.JobId, dto.ResumePath);

        await _notificationService.NotifyJobAppliedAsync(created, actorUserId: userId);

        // إشعار للشركة (اختياري)
        var detail = await _orderRepo.GetOrderDetailDtoByIdAsync(created.OrderId);
        return detail ?? new OrderDetailDto
        {
            OrderId = created.OrderId,
            JobId = created.JobId,
            UserId = created.UserId,
            CompanyId = created.CompanyId,
            ResumePath = created.ResumePath,
            SubmittedAt = created.SubmittedAt,
            OrderStatus = created.OrderStatus,
            JobTitle = created.Job?.Title ?? "",
            ApplicantFullName = created.User?.FullName ?? ""
        };
    }

    // 2) قراءات
    public Task<OrderDetailDto?> GetOrderDetailAsync(int orderId) =>
        _orderRepo.GetOrderDetailDtoByIdAsync(orderId);

    public Task<List<OrderSummaryDto>> GetUserSummariesAsync(int userId) =>
        _orderRepo.GetUserOrderSummariesAsync(userId);

    public Task<List<OrderSummaryDto>> GetCompanySummariesAsync(int companyId, string? status = null) =>
        _orderRepo.GetCompanyOrderSummariesAsync(companyId, status);
    public async Task<bool> SetUnderReviewAsync(int companyId, int orderId, int actorUserId, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.OrderStatus = OrderStatuses.UnderReview;
        if (note is not null) order.Note = note;
        await _db.SaveChangesAsync();

        // 🔔 إشعار المتقدّم
        await _notificationService.NotifyApplicationStatusChangedAsync(order, OrderStatuses.UnderReview, actorUserId);
        return true;
    }

    public async Task<bool> ScheduleInterviewAsync(int companyId, int orderId, int actorUserId, DateTimeOffset interviewAt, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.InterviewAt = interviewAt;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = OrderStatuses.Interview;
        await _db.SaveChangesAsync();

        // 🔔 إشعار المتقدّم (يتضمن الموعد)
        await _notificationService.NotifyApplicationStatusChangedAsync(order, OrderStatuses.Interview, actorUserId);
        return true;
    }

    public async Task<bool> MarkHiredAsync(int companyId, int orderId, int actorUserId, int hiredForJobId, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        var hiredJob = await _db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.JobId == hiredForJobId);
        if (hiredJob == null || hiredJob.CompanyId != companyId)
            throw new InvalidOperationException("Hired job not found or belongs to another company.");

        order.HiredForJobId = hiredForJobId;
        order.HiredAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = OrderStatuses.Hired;
        await _db.SaveChangesAsync();

        // 🔔 إشعار المتقدّم بالقبول
        await _notificationService.NotifyApplicationStatusChangedAsync(order, OrderStatuses.Hired, actorUserId);
        return true;
    }

    public async Task<bool> MarkRejectedAsync(int companyId, int orderId, int actorUserId, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.OrderStatus = OrderStatuses.Rejected;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        await _db.SaveChangesAsync();

        // 🔔 إشعار المتقدّم بالرفض
        await _notificationService.NotifyApplicationStatusChangedAsync(order, OrderStatuses.Rejected, actorUserId);
        return true;
    }


    public async Task<bool> UpdateNoteAsync(int companyId, int orderId, string? note)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.Note = note;
        await _db.SaveChangesAsync();
        return true;
    }

    // 4) حذف طلب يخصّ المستخدم نفسه
    public Task<bool> DeleteOwnOrderAsync(int userId, int orderId) =>
        _orderRepo.DeleteOrderAsync(userId, orderId);

    // 5) إحصائيات
    public async Task<UserOrderStatsDto> GetUserStatsAsync(int userId)
    {
        var q = await _db.Orders.AsNoTracking()
                    .Where(o => o.UserId == userId)
                    .GroupBy(o => o.OrderStatus)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .ToListAsync();

        int submitted = 0, under = 0, interview = 0, rejected = 0, hired = 0;
        int total = 0;
        foreach (var x in q)
        {
            total += x.Count;
            switch (x.Key)
            {
                case OrderStatuses.Submitted: submitted = x.Count; break;
                case OrderStatuses.UnderReview: under = x.Count; break;
                case OrderStatuses.Interview: interview = x.Count; break;
                case OrderStatuses.Rejected: rejected = x.Count; break;
                case OrderStatuses.Hired: hired = x.Count; break;
            }
        }
        return new UserOrderStatsDto(total, submitted, under, interview, rejected, hired);
    }

    public async Task<CompanyOrderStatsDto> GetCompanyStatsAsync(int companyId)
    {
        var q = await _db.Orders.AsNoTracking()
                    .Where(o => o.CompanyId == companyId)
                    .GroupBy(o => o.OrderStatus)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .ToListAsync();

        int submitted = 0, under = 0, interview = 0, rejected = 0, hired = 0;
        int total = 0;
        foreach (var x in q)
        {
            total += x.Count;
            switch (x.Key)
            {
                case OrderStatuses.Submitted: submitted = x.Count; break;
                case OrderStatuses.UnderReview: under = x.Count; break;
                case OrderStatuses.Interview: interview = x.Count; break;
                case OrderStatuses.Rejected: rejected = x.Count; break;
                case OrderStatuses.Hired: hired = x.Count; break;
            }
        }
        return new CompanyOrderStatsDto(total, submitted, under, interview, rejected, hired);
    }

    // ===== Helpers =====
    private Task<Order?> LoadOwnedOrderAsync(int companyId, int orderId) =>
        _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId && o.CompanyId == companyId);


}
