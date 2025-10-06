using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IOrderRepository
    {
        Task<Order> AddOrderAsync(Order order);
        Task<Order?> GetOrderByIdAsync(int orderId);
        Task<List<Order>> GetOrdersByJobIdAsync(int jobId);
        Task<List<Order>> GetOrdersByCompanyIdAsync(int companyId);
        Task<List<Order>> GetOrdersByApplicantIdAsync(int userId);
        Task<IEnumerable<Order>> GetOrdersByUserIdAsync(int userId);
        Task UpdateOrderStatusAsync(Order order);

        Task<Order?> GetOrderWithDetailsByIdAsync(int orderId);

        Task<bool> DeleteOrderAsync(int userId, int orderId);


        Task<OrderDetailDto?> GetOrderDetailDtoByIdAsync(int orderId);

        Task<List<OrderSummaryDto>> GetUserOrderSummariesAsync(int userId);


        Task<bool> HasAppliedAsync(int userId, int jobId);
        Task<Order?> GetByUserAndJobAsync(int userId, int jobId);
        Task<List<int>> GetAppliedJobIdsAsync(int userId);

        Task<Order> AddOrderUniqueAsync(int userId, int jobId, string? resumePath);
    }
}
