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
    public Task<OrderDetailDto?> GetOrderDetailAsync(int orderId) =>
        _orderRepo.GetOrderDetailDtoByIdAsync(orderId);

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
        // نجعل التحديثات الذرّية قدر الإمكان
        await using var tx = await _db.Database.BeginTransactionAsync();

        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        // تحقق أن الوظيفة التي سيوظَّف عليها تنتمي لنفس الشركة
        var hiredJob = await _db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.JobId == hiredForJobId);
        if (hiredJob == null || hiredJob.CompanyId != companyId)
            throw new InvalidOperationException("Hired job not found or belongs to another company.");

        // 1) تحديث حالة الطلب
        order.HiredForJobId = hiredForJobId; // إن وُجد هذا الحقل في الـ Order
        order.HiredAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = OrderStatuses.Hired;

        await _db.SaveChangesAsync();

        // 2) إضافة المستخدم إلى فريق الشركة إن لم يكن عضوًا
        var alreadyMember = await _db.CompanyUsers
            .AnyAsync(cu => cu.CompanyId == companyId && cu.UserId == order.UserId);

        if (!alreadyMember)
        {
            // نحاول الحصول على دور "Employee"
            var roleId = await _db.Roles
                .Where(r =>  r.RoleName == "Employee")
                .Select(r => (int?)r.RoleId)
                .FirstOrDefaultAsync();

            if (roleId is null)
            {
                // fallback: أول دور متاح للشركة
                roleId = await _db.Roles
                    .OrderBy(r => r.RoleId)
                    .Select(r => (int?)r.RoleId)
                    .FirstOrDefaultAsync();

                if (roleId is null)
                    throw new InvalidOperationException("NO_COMPANY_ROLE_DEFINED");
            }

            var cu = new CompanyUser
            {
                CompanyId = companyId,
                UserId = order.UserId,
                RoleId = roleId.Value,
            };

            _db.CompanyUsers.Add(cu);
            await _db.SaveChangesAsync();
        }

        // 3) إشعار المتقدّم
        await _notificationService.NotifyApplicationStatusChangedAsync(order, OrderStatuses.Hired, actorUserId);

        await tx.CommitAsync();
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
