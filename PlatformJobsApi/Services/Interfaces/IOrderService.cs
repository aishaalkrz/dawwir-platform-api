using PlatformJobsApi.DTOs.Orders;

public interface IOrderService
{
    Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto);

    Task<OrderDetailDto?> GetOrderDetailAsync(int orderId, int actorUserId);
    Task<List<OrderSummaryDto>> GetUserSummariesAsync(int userId);
    Task<List<OrderSummaryDto>> GetCompanySummariesAsync(int companyId, string? status = null);

    Task<bool> SetUnderReviewAsync(int companyId, int orderId, int actorUserId, string? note = null);
    Task<bool> ScheduleInterviewAsync(int companyId, int orderId, int actorUserId, DateTimeOffset interviewAt, string? note = null);
    Task<bool> MarkHiredAsync(int companyId, int orderId, int actorUserId, int hiredForJobId, string? note = null);
    Task<bool> MarkRejectedAsync(int companyId, int orderId, int actorUserId, string? note = null);

    Task<bool> UpdateNoteAsync(int companyId, int orderId, string? note);

    Task<bool> DeleteOwnOrderAsync(int userId, int orderId);

    Task<UserOrderStatsDto> GetUserStatsAsync(int userId);
    Task<CompanyOrderStatsDto> GetCompanyStatsAsync(int companyId);

    Task<bool> HasAppliedAsync(int userId, int jobId);
}
