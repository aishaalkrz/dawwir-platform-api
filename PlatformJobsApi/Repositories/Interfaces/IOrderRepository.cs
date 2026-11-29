using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IOrderRepository
    {
        // إنشاء
        public Task<Order> AddOrderUniqueAsync(int userId, int jobId, string? resumePath, string? coverLetter);

        // قراءة
        Task<Order?> GetOrderByIdAsync(int orderId);
        Task<Order?> GetOrderWithDetailsByIdAsync(int orderId);

        Task<List<Order>> GetOrdersByJobIdAsync(int jobId);                // كما كان
        Task<List<Order>> GetOrdersByJobAsync(int jobId, int companyId);   // جديد (مع الشركة)
        Task<List<Order>> GetOrdersByCompanyIdAsync(int companyId);
        Task<List<Order>> GetOrdersByApplicantIdAsync(int userId);
        Task<IEnumerable<Order>> GetOrdersByUserIdAsync(int userId);

        // Dto إسقاطات
        Task<OrderDetailDto?> GetOrderDetailDtoByIdAsync(int orderId, int actorUserId);
        Task<List<OrderSummaryDto>> GetUserOrderSummariesAsync(int userId);
        Task<List<OrderSummaryDto>> GetCompanyOrderSummariesAsync(int companyId, string? status = null);


        // تحديثات
        Task UpdateOrderStatusAsync(Order order); // إبقائها لمن يستخدمها
        Task<bool> UpdateNoteAsync(int orderId, string? note);

        // عمليات سير العمل الجديدة
        Task<bool> ScheduleInterviewAsync(int orderId, DateTimeOffset interviewAt, string? note = null);
        Task<bool> MarkHiredAsync(int orderId, int hiredForJobId, string? note = null);
        Task<bool> MarkRejectedAsync(int orderId, string? note = null);

        // حذف
        Task<bool> DeleteOrderAsync(int userId, int orderId);

        // تحقّقات
        Task<bool> HasAppliedAsync(int userId, int jobId);
        Task<Order?> GetByUserAndJobAsync(int userId, int jobId);
        Task<List<int>> GetAppliedJobIdsAsync(int userId);
    }
}
