using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepo;

        public OrderService(IOrderRepository orderRepo)
        {
            _orderRepo = orderRepo;
        }

        // ===== إنشاء طلب (مع منع التكرار) =====
        public async Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto)
        {
            // فحص مسبق سريع: هل هذا المستخدم قدّم على نفس الوظيفة؟
            if (await HasAppliedAsync(userId, dto.JobId))
                throw new InvalidOperationException("ALREADY_APPLIED");

            try
            {
                var order = new Order
                {
                    JobId = dto.JobId,
                    UserId = userId,
                    ResumePath = dto.ResumePath,
                    OrderStatus = "Pending" // أو Pending - سمِّها كما تريد
                };

                var created = await _orderRepo.AddOrderAsync(order);

                // نعيد تفاصيل الطلب (جاهزة من الريبو)
                var detail = await _orderRepo.GetOrderDetailDtoByIdAsync(created.OrderId);
                return detail ?? new OrderDetailDto
                {
                    OrderId = created.OrderId,
                    JobId = created.JobId,
                    JobTitle = "—",
                    UserId = created.UserId,
                    ApplicantFullName = "—",
                    ResumePath = created.ResumePath,
                    SubmittedAt = created.SubmittedAt,
                    OrderStatus = created.OrderStatus
                };
            }
            // حماية إضافية: لو تعارضنا مع فهرس التفرّد (حالة سباق)
            catch (DbUpdateException ex) when (IsUniqueKeyViolation(ex))
            {
                throw new InvalidOperationException("ALREADY_APPLIED");
            }
        }

        // ===== استرجاع =====
        public async Task<List<OrderSummaryDto>> GetOrdersByJobIdAsync(int jobId)
        {
            var orders = await _orderRepo.GetOrdersByJobIdAsync(jobId);
            return orders.Select(ToSummary).ToList();
        }

        public async Task<List<OrderSummaryDto>> GetOrdersByCompanyIdAsync(int companyId)
        {
            var orders = await _orderRepo.GetOrdersByCompanyIdAsync(companyId);
            return orders.Select(ToSummary).ToList();
        }

        public Task<IEnumerable<OrderSummaryDto>> GetOrdersByUserIdAsync(int userId)
        {
            // الريبو يعيد List<OrderSummaryDto> بالفعل
            return _orderRepo.GetUserOrderSummariesAsync(userId)
                             .ContinueWith(t => (IEnumerable<OrderSummaryDto>)t.Result);
        }

        public Task<OrderDetailDto?> GetOrderByIdAsync(int orderId)
            => _orderRepo.GetOrderDetailDtoByIdAsync(orderId);

        // ===== تحديث الحالة / السحب =====
        public async Task<bool> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequestDto dto)
        {
            var order = await _orderRepo.GetOrderByIdAsync(orderId);
            if (order == null) return false;

            order.OrderStatus = dto.OrderStatus;
            await _orderRepo.UpdateOrderStatusAsync(order);
            return true;
        }

        public Task<bool> WithdrawOrderAsync(int userId, int orderId)
          => _orderRepo.DeleteOrderAsync(userId, orderId);


        // ===== فحوصات مفيدة للفرونت =====

        // هل المستخدم قدّم على هذه الوظيفة؟
        public async Task<bool> HasAppliedAsync(int userId, int jobId)
        {
            // نستخدم طلبات المستخدم ثم نفحص وجود نفس الـ JobId (استدعاء واحد للريبو)
            var myOrders = await _orderRepo.GetOrdersByUserIdAsync(userId);
            return myOrders.Any(o => o.JobId == jobId);
        }

        // جميع الـ JobIds التي قدّم لها المستخدم
        public async Task<List<int>> GetAppliedJobIdsAsync(int userId)
        {
            var myOrders = await _orderRepo.GetOrdersByUserIdAsync(userId);
            return myOrders.Select(o => o.JobId).Distinct().ToList();
        }

        // =================== مساعدات داخلية ===================
        private static bool IsUniqueKeyViolation(DbUpdateException ex)
        {
            if (ex.InnerException is SqlException sql)
                return sql.Number == 2601 || sql.Number == 2627; // Unique index / PK
            return false;
        }

        private static OrderSummaryDto ToSummary(Order o) => new OrderSummaryDto
        {
            OrderId = o.OrderId,
            JobId = o.JobId,
            UserId = o.UserId,
            ResumePath = o.ResumePath,
            JobTitle = o.Job != null ? o.Job.Title : "—",
            ApplicantFullName = o.User != null
                ? (o.User.FullName ?? o.User.Email ?? "—")
                : "—",
            SubmittedAt = o.SubmittedAt,
            OrderStatus = o.OrderStatus
        };
    }
}
