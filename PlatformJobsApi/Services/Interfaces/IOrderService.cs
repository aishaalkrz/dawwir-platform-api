using PlatformJobsApi.DTOs.Orders;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IOrderService
    {
        // إنشاء طلب
        Task<OrderDetailDto> SubmitOrderAsync(int userId, CreateOrderRequestDto dto);

        // استرجاع
        Task<List<OrderSummaryDto>> GetOrdersByJobIdAsync(int jobId);
        Task<List<OrderSummaryDto>> GetOrdersByCompanyIdAsync(int companyId);
        Task<IEnumerable<OrderSummaryDto>> GetOrdersByUserIdAsync(int userId);
        Task<OrderDetailDto?> GetOrderByIdAsync(int orderId);

        // تحديث/سحب
        Task<bool> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequestDto dto);
        Task<bool> WithdrawOrderAsync(int userId, int orderId);

        // فحص: هل سبق التقديم على وظيفة معيّنة؟
        Task<bool> HasAppliedAsync(int userId, int jobId);

        // جميع معرفات الوظائف التي تقدّم لها المستخدم (تفيد لتعطيل زر "تقديم")
        Task<List<int>> GetAppliedJobIdsAsync(int userId);
    }
}
