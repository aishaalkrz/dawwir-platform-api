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
            // منطق جلب الطلبات لوظيفة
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
            // منطق جلب الطلبات لشركة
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
            // منطق جلب الطلبات لمستخدم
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

        public async Task<bool> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequestDto dto)
        {
            // منطق تحديث الحالة
            var order = await _orderRepo.GetOrderByIdAsync(orderId);
            if (order == null) return false;

            order.OrderStatus = dto.OrderStatus;
            await _orderRepo.UpdateOrderStatusAsync(order);
            return true;
        }
    }

}

