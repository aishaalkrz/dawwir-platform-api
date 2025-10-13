using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Features.Admin;

/// <summary>
/// لوحة تحكم الإدارة - جميع عمليات الأدمن
/// </summary>
[ApiController]
[Route("api/admin")]
[Produces("application/json")]
[Authorize(Roles = "system:Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _svc;
    private readonly ILogger<AdminController> _logger;

    public AdminController(IAdminService svc, ILogger<AdminController> logger)
    {
        _svc = svc;
        _logger = logger;
    }

    // =========================
    //       📊 Dashboard
    // =========================

    /// <summary>ملخص لوحة التحكم - إحصائيات شاملة للنظام</summary>
    /// <remarks>
    /// يعيد إحصائيات شاملة عن:
    /// - المستخدمين (الكل، النشطون، المعلقون)
    /// - الشركات (الكل، المعتمدة، بانتظار الموافقة، المعلقة)
    /// - الوظائف (الكل، المفتوحة، المغلقة)
    /// - الطلبات (الكل، المقبولة، المرفوضة، الجديدة في آخر 7 أيام)
    /// </remarks>
    [HttpGet("dashboard/summary")]
    [ProducesResponseType(typeof(AdminDashboardSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DashboardSummary(CancellationToken ct = default)
    {
        try
        {
            var summary = await _svc.GetDashboardSummaryAsync(ct);
            return Ok(summary);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[GetSummaryAsync] " + ex);
            _logger.LogError(ex, "خطأ في تحميل ملخص لوحة التحكم");
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    // =========================
    //       👥 Users
    // =========================

    /// <summary>قائمة المستخدمين مع فلترة/فرز/ترقيم</summary>
    [HttpPost("users/list")]
    [ProducesResponseType(typeof(PagedResult<AdminUserListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UsersList(
        [FromBody] AdminUserListRequest req,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.GetUsersAsync(req, ct);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل قائمة المستخدمين");
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    /// <summary>تفاصيل مستخدم واحد</summary>
    [HttpGet("users/{userId:int}")]
    [ProducesResponseType(typeof(AdminUserDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UserDetail(
        [FromRoute] int userId,
        CancellationToken ct = default)
    {
        try
        {
            var dto = await _svc.GetUserAsync(userId, ct);
            return dto is null ? NotFound(new { message = "المستخدم غير موجود" }) : Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل تفاصيل المستخدم {UserId}", userId);
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    /// <summary>تفعيل مستخدم</summary>
    [HttpPost("users/activate")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateUser(
        [FromBody] AdminUserActivateCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.ActivateUserAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "المستخدم غير موجود" });

            _logger.LogInformation("تم تفعيل المستخدم {UserId} بواسطة الأدمن", cmd.UserId);
            return Ok(new { success = true, message = "تم تفعيل المستخدم بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تفعيل المستخدم {UserId}", cmd.UserId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    /// <summary>تعطيل مستخدم مع سبب اختياري</summary>
    [HttpPost("users/deactivate")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateUser(
        [FromBody] AdminUserDeactivateCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.DeactivateUserAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "المستخدم غير موجود" });

            _logger.LogWarning("تم تعطيل المستخدم {UserId} بواسطة الأدمن. السبب: {Reason}",
                cmd.UserId, cmd.Reason ?? "غير محدد");

            return Ok(new { success = true, message = "تم تعطيل المستخدم بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تعطيل المستخدم {UserId}", cmd.UserId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    /// <summary>حذف دائم لمستخدم (حذر!)</summary>
    [HttpPost("users/hard-delete")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> HardDeleteUser(
        [FromBody] AdminUserHardDeleteCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.HardDeleteUserAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "المستخدم غير موجود" });

            _logger.LogWarning("تم حذف المستخدم {UserId} نهائياً بواسطة الأدمن", cmd.UserId);
            return Ok(new { success = true, message = "تم حذف المستخدم نهائياً" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في حذف المستخدم {UserId}", cmd.UserId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    // =========================
    //       🏢 Companies
    // =========================

    /// <summary>قائمة الشركات مع فلترة/فرز/ترقيم</summary>
    [HttpPost("companies/list")]
    [ProducesResponseType(typeof(PagedResult<AdminCompanyListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CompaniesList(
        [FromBody] AdminCompanyListRequest req,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.GetCompaniesAsync(req, ct);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل قائمة الشركات");
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    /// <summary>تفاصيل شركة واحدة</summary>
    [HttpGet("companies/{companyId:int}")]
    [ProducesResponseType(typeof(AdminCompanyDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompanyDetail(
        [FromRoute] int companyId,
        CancellationToken ct = default)
    {
        try
        {
            var dto = await _svc.GetCompanyAsync(companyId, ct);
            return dto is null ? NotFound(new { message = "الشركة غير موجودة" }) : Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل تفاصيل الشركة {CompanyId}", companyId);
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    /// <summary>تغيير حالة الشركة (Approved/Pending/Rejected/Suspended...)</summary>
    [HttpPost("companies/set-status")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetCompanyStatus(
        [FromBody] AdminCompanySetStatusCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.SetCompanyStatusAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "الشركة غير موجودة" });

            _logger.LogInformation("تم تغيير حالة الشركة {CompanyId} إلى {Status}",
                cmd.CompanyId, cmd.CompanyStatus);

            return Ok(new { success = true, message = "تم تحديث حالة الشركة بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تغيير حالة الشركة {CompanyId}", cmd.CompanyId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    // =========================
    //       💼 Jobs
    // =========================

    /// <summary>قائمة الوظائف مع فلترة/فرز/ترقيم</summary>
    [HttpPost("jobs/list")]
    [ProducesResponseType(typeof(PagedResult<AdminJobListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> JobsList(
        [FromBody] AdminJobListRequest req,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.GetJobsAsync(req, ct);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل قائمة الوظائف");
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    /// <summary>تفاصيل وظيفة واحدة</summary>
    [HttpGet("jobs/{companyId:int}/{jobId:int}")]
    [ProducesResponseType(typeof(AdminJobDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> JobDetail(
        [FromRoute] int companyId,
        [FromRoute] int jobId,
        CancellationToken ct = default)
    {
        try
        {
            var dto = await _svc.GetJobAsync(jobId, companyId, ct);
            return dto is null ? NotFound(new { message = "الوظيفة غير موجودة" }) : Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل تفاصيل الوظيفة {JobId}", jobId);
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    /// <summary>تغيير حالة الوظيفة (open/paused/closed/filled/cancelled ...)</summary>
    [HttpPost("jobs/set-status")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetJobStatus(
        [FromBody] AdminJobSetStatusCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.SetJobStatusAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "الوظيفة غير موجودة" });

            _logger.LogInformation("تم تغيير حالة الوظيفة {JobId} إلى {Status}",
                cmd.JobId, cmd.JobStatus);

            return Ok(new { success = true, message = "تم تحديث حالة الوظيفة بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تغيير حالة الوظيفة {JobId}", cmd.JobId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    // =========================
    //       📋 Orders
    // =========================

    /// <summary>قائمة الطلبات مع فلترة/فرز/ترقيم</summary>
    [HttpPost("orders/list")]
    [ProducesResponseType(typeof(PagedResult<AdminOrderListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> OrdersList(
        [FromBody] AdminOrderListRequest req,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.GetOrdersAsync(req, ct);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل قائمة الطلبات");
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    /// <summary>تفاصيل طلب واحد</summary>
    [HttpGet("orders/{orderId:int}")]
    [ProducesResponseType(typeof(AdminOrderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> OrderDetail(
        [FromRoute] int orderId,
        CancellationToken ct = default)
    {
        try
        {
            var dto = await _svc.GetOrderAsync(orderId, ct);
            return dto is null ? NotFound(new { message = "الطلب غير موجود" }) : Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل تفاصيل الطلب {OrderId}", orderId);
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    /// <summary>تغيير حالة الطلب (submitted/in_review/interview/rejected/hired ...)</summary>
    [HttpPost("orders/set-status")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetOrderStatus(
        [FromBody] AdminOrderSetStatusCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.SetOrderStatusAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "الطلب غير موجود" });

            _logger.LogInformation("تم تغيير حالة الطلب {OrderId} إلى {Status}",
                cmd.OrderId, cmd.OrderStatus);

            return Ok(new { success = true, message = "تم تحديث حالة الطلب بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تغيير حالة الطلب {OrderId}", cmd.OrderId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    /// <summary>جدولة مقابلة لطلب معين</summary>
    [HttpPost("orders/schedule-interview")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ScheduleInterview(
        [FromBody] AdminOrderScheduleInterviewCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.ScheduleInterviewAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "الطلب غير موجود" });

            _logger.LogInformation("تم جدولة مقابلة للطلب {OrderId} في {InterviewAt}",
                cmd.OrderId, cmd.InterviewAt);

            return Ok(new { success = true, message = "تم جدولة المقابلة بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في جدولة مقابلة للطلب {OrderId}", cmd.OrderId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    /// <summary>تعليم الطلب كـ "تم التوظيف"</summary>
    [HttpPost("orders/mark-hired")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkHired(
        [FromBody] AdminOrderMarkHiredCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.MarkHiredAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "الطلب غير موجود" });

            _logger.LogInformation("تم تعليم الطلب {OrderId} كـ موظف", cmd.OrderId);
            return Ok(new { success = true, message = "تم تعليم الطلب كموظف بنجاح" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تعليم الطلب {OrderId} كموظف", cmd.OrderId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    /// <summary>رفض الطلب مع ملاحظة اختيارية</summary>
    [HttpPost("orders/reject")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectOrder(
        [FromBody] AdminOrderRejectCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.RejectOrderAsync(cmd, ct);

            if (!result)
                return NotFound(new { message = "الطلب غير موجود" });

            _logger.LogInformation("تم رفض الطلب {OrderId}", cmd.OrderId);
            return Ok(new { success = true, message = "تم رفض الطلب" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في رفض الطلب {OrderId}", cmd.OrderId);
            return StatusCode(500, new { message = "حدث خطأ في العملية" });
        }
    }

    // =========================
    //       ⭐ Reviews
    // =========================

    /// <summary>قائمة التقييمات مع فلترة/فرز/ترقيم</summary>
    [HttpPost("reviews/list")]
    [ProducesResponseType(typeof(PagedResult<AdminReviewListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewsList(
        [FromBody] AdminReviewListRequest req,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _svc.GetReviewsAsync(req, ct);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ في تحميل قائمة التقييمات");
            return StatusCode(500, new { message = "حدث خطأ في تحميل البيانات" });
        }
    }

    [HttpGet("dashboard/timeseries")]
    [ProducesResponseType(typeof(AdminTimeSeriesResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTimeSeries([FromQuery] int days = 30, CancellationToken ct = default)
    {
        var res = await _svc.GetDashboardTimeSeriesAsync(days, ct);
        return Ok(res);
    }



    [HttpGet("dashboard/top-companies")]
    public async Task<ActionResult<List<AdminTopCompanyDto>>> TopCompanies([FromQuery] int top = 5, CancellationToken ct = default)
    {
        var list = await _svc.GetTopCompaniesAsync(top, ct);
        return Ok(list);
    }
}