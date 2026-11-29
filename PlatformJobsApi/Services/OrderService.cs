using PlatformJobsApi.Services.Files;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

public class OrderService : IOrderService
{
    private readonly ProfileFileStore _files;
    private readonly IOrderRepository _orderRepo;
    private readonly PlatformJobsContext _db;
    private readonly INotificationService _notificationService;
    private readonly IProfileCompletenessService _completeness;

    public OrderService(
        IOrderRepository orderRepo,
        PlatformJobsContext db,
        INotificationService notificationService,
        IProfileCompletenessService completeness, ProfileFileStore files)
    {
        _orderRepo = orderRepo;
        _db = db;
        _notificationService = notificationService;
        _completeness = completeness;
        _files = files;
    }

    // ==============================
    // 1) تقديم طلب من مستخدم
    // ==============================
    public async Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto)
    {

        if (!string.IsNullOrEmpty(dto.ResumePath) &&
            (!_files.Owns(userId, dto.ResumePath) || !_files.Exists(userId, dto.ResumePath)))
            throw new ArgumentException("Invalid or unowned resume identifier. Upload a new resume first.");
        await _completeness.EnsureCanApplyAsync(userId);

        if (await _orderRepo.HasAppliedAsync(userId, dto.JobId))
            throw new InvalidOperationException("ALREADY_APPLIED");

        var job = await _db.Jobs.AsNoTracking()
            .Where(j => j.JobId == dto.JobId)
            .Select(j => new { j.JobId, j.CompanyId, j.Title })
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("JOB_NOT_FOUND");

        var isMember = await _db.CompanyUsers.AnyAsync(cu => cu.CompanyId == job.CompanyId && cu.UserId == userId);
        if (isMember) throw new InvalidOperationException("CANNOT_APPLY_TO_OWN_COMPANY");

        var order = new Order
        {
            JobId = job.JobId,
            CompanyId = job.CompanyId,
            UserId = userId,
            ResumePath = dto.ResumePath,
            CoverLetter = dto.CoverLetter,
            OrderStatus = OrderStatuses.Submitted,
            SubmittedAt = DateTime.UtcNow
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(); // ← مهم قبل إشعار الشركة ليكون عندنا OrderId

        // ✅ إشعار الشركة بوجود طلب جديد + بث SignalR إلى مجموعة company:{companyId}
        try
        {
            await _notificationService.NotifyJobAppliedAsync(order, userId);
        }
        catch (Exception ex)
        {
            // لا تكسر إنشاء الطلب بسبب الإشعارات؛ سجل فقط إن أردت
            // _logger.LogError(ex, "NotifyJobApplied failed for order {OrderId}", order.OrderId);
        }

        return new OrderDetailDto
        {
            OrderId = order.OrderId,
            JobId = order.JobId,
            CompanyId = order.CompanyId,
            OrderStatus = order.OrderStatus,
            SubmittedAt = order.SubmittedAt,
            JobTitle = job.Title,
            ResumePath = order.ResumePath,
            CoverLetter = order.CoverLetter
        };
    }

    // ==============================
    // 2) قراءات
    // ==============================
    public Task<OrderDetailDto?> GetOrderDetailAsync(int orderId, int actorUserId) =>
        _orderRepo.GetOrderDetailDtoByIdAsync(orderId, actorUserId);

    public Task<List<OrderSummaryDto>> GetUserSummariesAsync(int userId) =>
        _orderRepo.GetUserOrderSummariesAsync(userId);

    public Task<List<OrderSummaryDto>> GetCompanySummariesAsync(int companyId, string? status = null) =>
        _orderRepo.GetCompanyOrderSummariesAsync(companyId, status);

    // ==============================
    // 3) تغيير الحالة + إشعارات
    // ==============================
    public async Task<bool> SetUnderReviewAsync(int companyId, int orderId, int actorUserId, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.OrderStatus = OrderStatuses.UnderReview;
        if (note is not null) order.Note = note;
        await _db.SaveChangesAsync();

        await _notificationService.NotifyApplicationStatusChangedAsync(order, OrderStatuses.UnderReview, actorUserId);
        return true;
    }

    public async Task<bool> ScheduleInterviewAsync(int companyId, int orderId, int actorUserId, DateTimeOffset interviewAt, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.InterviewAt = interviewAt; // مخزّن كـ UTC/Offset بحسب نوع العمود
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = OrderStatuses.Interview;
        await _db.SaveChangesAsync();

        await _notificationService.NotifyApplicationStatusChangedAsync(order, OrderStatuses.Interview, actorUserId);
        return true;
    }

    public async Task<bool> MarkHiredAsync(int companyId, int orderId, int actorUserId, int hiredForJobId, string? note = null)
    {
        // The existing application-manager role set; claims alone cannot authorize hiring.
        var canManage = await _db.CompanyUsers.AnyAsync(c => c.CompanyId == companyId &&
            c.UserId == actorUserId && c.User.IsActive && c.Role.RoleScope == "Company" &&
            (c.Role.RoleName == "Owner" || c.Role.RoleName == "HR" || c.Role.RoleName == "Recruiter"));
        if (!canManage) throw new UnauthorizedAccessException("Current company membership required.");

        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;
        var hiredJob = await _db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.JobId == hiredForJobId);
        if (hiredJob == null || hiredJob.CompanyId != companyId)
            throw new InvalidOperationException("Hired job not found or belongs to another company.");

        // Hiring updates the application only. Employee management is a separate workflow.
        // Join a caller-owned transaction (e.g. a rolled-back integration fixture) when present.
        await using var tx = _db.Database.CurrentTransaction == null
            ? await _db.Database.BeginTransactionAsync() : null;

        order.HiredForJobId = hiredForJobId;
        order.HiredAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = OrderStatuses.Hired;
        // Preserve transactional application changes and notification persistence.
        await _db.SaveChangesAsync();
        await _notificationService.NotifyApplicationStatusChangedAsync(order, OrderStatuses.Hired, actorUserId);
        if (tx != null) await tx.CommitAsync();
        return true;
    }

    public async Task<bool> MarkRejectedAsync(int companyId, int orderId, int actorUserId, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.OrderStatus = OrderStatuses.Rejected;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        await _db.SaveChangesAsync();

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

    // ==============================
    // 4) حذف طلب يخصّ المستخدم نفسه
    // ==============================
    public Task<bool> DeleteOwnOrderAsync(int userId, int orderId) =>
        _orderRepo.DeleteOrderAsync(userId, orderId);

    // ==============================
    // 5) إحصائيات
    // ==============================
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

    // ==============================
    // Helpers
    // ==============================
    private Task<Order?> LoadOwnedOrderAsync(int companyId, int orderId) =>
        _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId && o.CompanyId == companyId);

    public Task<bool> HasAppliedAsync(int userId, int jobId) =>
        _orderRepo.HasAppliedAsync(userId, jobId);
}
