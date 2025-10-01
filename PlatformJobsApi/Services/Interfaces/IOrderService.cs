using PlatformJobsApi.DTOs.Orders;
namespace PlatformJobsApi.Services.Interfaces
{
    public interface IOrderService
    {

        Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto);
        Task<List<OrderSummaryDto>> GetOrdersByJobIdAsync(int jobId);
        Task<List<OrderSummaryDto>> GetOrdersByCompanyIdAsync(int companyId);
        Task<List<OrderSummaryDto>> GetOrdersByUserIdAsync(int userId);
        Task<bool> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequestDto dto, int actorUserId);

    }
}
