using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepo;
        private readonly INotificationService _notificationService;

        public OrderService(IOrderRepository orderRepo, INotificationService notificationService)
        {
            _orderRepo = orderRepo;
            _notificationService = notificationService;
        }

        public async Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto)
        {
            // منطق تقديم الطلب على وظيفة
            var order = new Order
            {
                JobId = dto.JobId,
                UserId = userId,
                ResumePath = dto.ResumePath,
                SubmittedAt = DateTime.UtcNow,
                OrderStatus = "Pending"
            };

            order = await _orderRepo.AddOrderAsync(order);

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
            {
                OrderId = order.OrderId,
                JobId = order.JobId,
                UserId = order.UserId,
                ResumePath = order.ResumePath,
                SubmittedAt = order.SubmittedAt,
                OrderStatus = order.OrderStatus
            }).ToList();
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
        }
    }
}
