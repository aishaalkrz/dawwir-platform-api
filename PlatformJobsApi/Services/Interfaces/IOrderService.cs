using PlatformJobsApi.DTOs.Orders;

public interface IOrderService
{
    Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto);

    Task<OrderDetailDto?> GetOrderDetailAsync(int orderId);
    Task<List<OrderSummaryDto>> GetUserSummariesAsync(int userId);
    Task<List<OrderSummaryDto>> GetCompanySummariesAsync(int companyId, string? status = null);

    Task<bool> SetUnderReviewAsync(int companyId, int orderId, string? note = null);
    Task<bool> ScheduleInterviewAsync(int companyId, int orderId, DateTimeOffset interviewAt, string? note = null);
    Task<bool> MarkHiredAsync(int companyId, int orderId, int hiredForJobId, string? note = null);
    Task<bool> MarkRejectedAsync(int companyId, int orderId, string? note = null);
    Task<bool> UpdateNoteAsync(int companyId, int orderId, string? note);

        Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto);
        Task<List<OrderSummaryDto>> GetOrdersByJobIdAsync(int jobId);
        Task<List<OrderSummaryDto>> GetOrdersByCompanyIdAsync(int companyId);
        Task<List<OrderSummaryDto>> GetOrdersByUserIdAsync(int userId);
        Task<bool> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequestDto dto, int actorUserId);

    Task<bool> DeleteOwnOrderAsync(int userId, int orderId);

    Task<UserOrderStatsDto> GetUserStatsAsync(int userId);
    Task<CompanyOrderStatsDto> GetCompanyStatsAsync(int companyId);
}
