using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

public class OrderService : IOrderService

{
    private readonly IOrderRepository _orderRepo;
    private readonly PlatformJobsContext _db;

    public OrderService(IOrderRepository orderRepo, PlatformJobsContext db)
    {
        private readonly IOrderRepository _orderRepo;
        private readonly INotificationService _notificationService;

        public OrderService(IOrderRepository orderRepo, INotificationService notificationService)
        {
            _orderRepo = orderRepo;
            _notificationService = notificationService;
        }

        _orderRepo = orderRepo;
        _db = db;
    }

    // 1) تقديم طلب من مستخدم
    public async Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto)
    {
        // يمنع التكرار بحسب (UserId, JobId)
        if (await _orderRepo.HasAppliedAsync(userId, dto.JobId))
            throw new InvalidOperationException("ALREADY_APPLIED");

        var created = await _orderRepo.AddOrderUniqueAsync(userId, dto.JobId, dto.ResumePath);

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

            // إشعار الشركة (HR/Owner) أن المستخدم قدّم على الوظيفة
            await _notificationService.NotifyJobAppliedAsync(order, userId);

            return new OrderDetailDto
            {
                OrderId = order.OrderId,
                JobId = order.JobId,
                UserId = order.UserId,
                ResumePath = order.ResumePath,
                SubmittedAt = order.SubmittedAt,
                OrderStatus = order.OrderStatus
            };
        }

        public async Task<List<OrderSummaryDto>> GetOrdersByJobIdAsync(int jobId)
        {
            //منطق جلب الطلبات لوظيفة
            var orders = await _orderRepo.GetOrdersByJobIdAsync(jobId);
            return orders.Select(order => new OrderSummaryDto
            {
                OrderId = order.OrderId,
                JobId = order.JobId,
                UserId = order.UserId,
                ResumePath = order.ResumePath,
                SubmittedAt = order.SubmittedAt,
                OrderStatus = order.OrderStatus
            }).ToList();
        }

        public async Task<List<OrderSummaryDto>> GetOrdersByCompanyIdAsync(int companyId)
        {
            //منطق جلب الطلبات لشركة
            var orders = await _orderRepo.GetOrdersByCompanyIdAsync(companyId);
            return orders.Select(order => new OrderSummaryDto
            {
                OrderId = order.OrderId,
                JobId = order.JobId,
                UserId = order.UserId,
                ResumePath = order.ResumePath,
                SubmittedAt = order.SubmittedAt,
                OrderStatus = order.OrderStatus
            }).ToList();
        }

        public async Task<List<OrderSummaryDto>> GetOrdersByUserIdAsync(int userId)
        {
            //منطق جلب الطلبات لمستخدم
            var orders = await _orderRepo.GetOrdersByUserIdAsync(userId);
            return orders.Select(order => new OrderSummaryDto
    public Task<List<OrderSummaryDto>> GetUserSummariesAsync(int userId) =>
        _orderRepo.GetUserOrderSummariesAsync(userId);

    public Task<List<OrderSummaryDto>> GetCompanySummariesAsync(int companyId, string? status = null) =>
        _orderRepo.GetCompanyOrderSummariesAsync(companyId, status);

    // 3) تحديثات حالة (بتحقق ملكية الشركة للطلب)
    public async Task<bool> SetUnderReviewAsync(int companyId, int orderId, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.OrderStatus = OrderStatuses.UnderReview;
        if (note is not null) order.Note = note;
        await _db.SaveChangesAsync();


        return true;
    }

    public async Task<bool> ScheduleInterviewAsync(int companyId, int orderId, DateTimeOffset interviewAt, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.InterviewAt = interviewAt;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = OrderStatuses.Interview;
        await _db.SaveChangesAsync();

      

        return true;
    }

    public async Task<bool> MarkHiredAsync(int companyId, int orderId, int hiredForJobId, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        // تأكّد أن الوظيفة المُعيّن عليها موجودة وتنتمي لنفس الشركة
        var hiredJob = await _db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.JobId == hiredForJobId);
        if (hiredJob == null || hiredJob.CompanyId != companyId)
            throw new InvalidOperationException("Hired job not found or belongs to another company.");

        order.HiredForJobId = hiredForJobId;
        order.HiredAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        order.OrderStatus = OrderStatuses.Hired;
        await _db.SaveChangesAsync();

       

        return true;
    }

    public async Task<bool> MarkRejectedAsync(int companyId, int orderId, string? note = null)
    {
        var order = await LoadOwnedOrderAsync(companyId, orderId);
        if (order == null) return false;

        order.OrderStatus = OrderStatuses.Rejected;
        if (!string.IsNullOrWhiteSpace(note)) order.Note = note;
        await _db.SaveChangesAsync();

     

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

        // ← التوقيع الجديد مع actorUserId
        public async Task<bool> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequestDto dto, int actorUserId)
        {
            //منطق تحديث حالة
            var order = await _orderRepo.GetOrderByIdAsync(orderId);
            if (order == null) return false;

            order.OrderStatus = dto.OrderStatus;
            await _orderRepo.UpdateOrderStatusAsync(order);

            // إشعار المتقدّم عند القبول/الرفض
            if (dto.OrderStatus.Equals("Accepted", StringComparison.OrdinalIgnoreCase) ||
                dto.OrderStatus.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
            {
                await _notificationService.NotifyApplicationStatusChangedAsync(order, dto.OrderStatus, actorUserId);
            }

            return true;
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
