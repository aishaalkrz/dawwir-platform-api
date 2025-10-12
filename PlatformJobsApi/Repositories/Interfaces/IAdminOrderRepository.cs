using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IAdminOrderRepository
    {
        Task<PagedResult<AdminOrderListItemDto>> GetOrdersAsync(AdminOrderListRequest req, CancellationToken ct);
        Task<AdminOrderDetailDto?> GetOrderAsync(int orderId, CancellationToken ct);
        Task<bool> SetStatusAsync(int orderId, string status, CancellationToken ct);
        Task<bool> ScheduleInterviewAsync(int orderId, DateTimeOffset at, string? note, CancellationToken ct);
        Task<bool> MarkHiredAsync(int orderId, DateTimeOffset hiredAt, int hiredForJobId, CancellationToken ct);
        Task<bool> RejectAsync(int orderId, string? note, CancellationToken ct);
    }
}
