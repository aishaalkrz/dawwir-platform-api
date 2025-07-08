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
    }
}
