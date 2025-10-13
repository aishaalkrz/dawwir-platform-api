using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Services.Interfaces;

/// <summary>
/// واجهة خدمة الإدارة - تجمع كل عمليات الأدمن
/// </summary>
public interface IAdminService
{
    // ===== Dashboard =====
    /// <summary>الحصول على ملخص لوحة التحكم</summary>
    Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken ct = default);

    // ===== Users =====
    /// <summary>قائمة المستخدمين مع فلترة وترقيم</summary>
    Task<PagedResult<AdminUserListItemDto>> GetUsersAsync(
        AdminUserListRequest req, CancellationToken ct = default);

    /// <summary>تفاصيل مستخدم واحد</summary>
    Task<AdminUserDetailDto?> GetUserAsync(int userId, CancellationToken ct = default);

    /// <summary>تفعيل مستخدم</summary>
    Task<bool> ActivateUserAsync(AdminUserActivateCommand cmd, CancellationToken ct = default);

    /// <summary>تعطيل مستخدم</summary>
    Task<bool> DeactivateUserAsync(AdminUserDeactivateCommand cmd, CancellationToken ct = default);

    /// <summary>حذف نهائي لمستخدم</summary>
    Task<bool> HardDeleteUserAsync(AdminUserHardDeleteCommand cmd, CancellationToken ct = default);

    // ===== Companies =====
    /// <summary>قائمة الشركات مع فلترة وترقيم</summary>
    Task<PagedResult<AdminCompanyListItemDto>> GetCompaniesAsync(
        AdminCompanyListRequest req, CancellationToken ct = default);

    /// <summary>تفاصيل شركة واحدة</summary>
    Task<AdminCompanyDetailDto?> GetCompanyAsync(int companyId, CancellationToken ct = default);

    /// <summary>تغيير حالة الشركة</summary>
    Task<bool> SetCompanyStatusAsync(AdminCompanySetStatusCommand cmd, CancellationToken ct = default);

    // ===== Jobs =====
    /// <summary>قائمة الوظائف مع فلترة وترقيم</summary>
    Task<PagedResult<AdminJobListItemDto>> GetJobsAsync(
        AdminJobListRequest req, CancellationToken ct = default);

    /// <summary>تفاصيل وظيفة واحدة</summary>
    Task<AdminJobDetailDto?> GetJobAsync(int jobId, int companyId, CancellationToken ct = default);

    /// <summary>تغيير حالة الوظيفة</summary>
    Task<bool> SetJobStatusAsync(AdminJobSetStatusCommand cmd, CancellationToken ct = default);

    // ===== Orders =====
    /// <summary>قائمة الطلبات مع فلترة وترقيم</summary>
    Task<PagedResult<AdminOrderListItemDto>> GetOrdersAsync(
        AdminOrderListRequest req, CancellationToken ct = default);

    /// <summary>تفاصيل طلب واحد</summary>
    Task<AdminOrderDetailDto?> GetOrderAsync(int orderId, CancellationToken ct = default);

    /// <summary>تغيير حالة الطلب</summary>
    Task<bool> SetOrderStatusAsync(AdminOrderSetStatusCommand cmd, CancellationToken ct = default);

    /// <summary>جدولة مقابلة</summary>
    Task<bool> ScheduleInterviewAsync(
        AdminOrderScheduleInterviewCommand cmd, CancellationToken ct = default);

    /// <summary>تعليم الطلب كـ "تم التوظيف"</summary>
    Task<bool> MarkHiredAsync(AdminOrderMarkHiredCommand cmd, CancellationToken ct = default);

    /// <summary>رفض الطلب</summary>
    Task<bool> RejectOrderAsync(AdminOrderRejectCommand cmd, CancellationToken ct = default);

    // ===== Reviews =====
    /// <summary>قائمة التقييمات مع فلترة وترقيم</summary>
    Task<PagedResult<AdminReviewListItemDto>> GetReviewsAsync(
        AdminReviewListRequest req, CancellationToken ct = default);

    Task<AdminTimeSeriesResponse> GetDashboardTimeSeriesAsync(int days, CancellationToken ct = default);

    Task<List<AdminTopCompanyDto>> GetTopCompaniesAsync(int top = 5, CancellationToken ct = default);
}