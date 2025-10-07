using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;
using System.Security.Claims;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/order")] // أبقيته مفردًا كما كتبتِ
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly IWebHostEnvironment _env;

        public OrderController(IOrderService orderService, IWebHostEnvironment env)
        {
            _orderService = orderService;
            _env = env;
        }

        // ===================== Submit (رفع سيرة/مسار جاهز) =====================
        [HttpPost]
        [RequestSizeLimit(20_000_000)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> SubmitOrder([FromForm] CreateOrderFormDto form)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return Unauthorized(ApiResponse<string>.Fail("Invalid or missing user id in token."));

            if (form.JobId <= 0)
                return BadRequest(ApiResponse<string>.Fail("JobId is required."));

            // اختيارياً: حفظ الملف إن وُجد
            string? resumePath = null;
            if (form.Resume is not null && form.Resume.Length > 0)
            {
                var allowedExt = new[] { ".pdf", ".doc", ".docx" };
                var ext = Path.GetExtension(form.Resume.FileName).ToLowerInvariant();
                if (!allowedExt.Contains(ext))
                    return BadRequest(ApiResponse<string>.Fail("Unsupported resume file type. Allowed: .pdf, .doc, .docx"));

                var root = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
                var uploadsRoot = Path.Combine(root, "uploads", "resumes");
                Directory.CreateDirectory(uploadsRoot);

                var fileName = $"{Guid.NewGuid():N}{ext}";
                var fullPath = Path.Combine(uploadsRoot, fileName);
                await using (var stream = System.IO.File.Create(fullPath))
                    await form.Resume.CopyToAsync(stream);

                var relative = Path.Combine("uploads", "resumes", fileName).Replace("\\", "/");
                resumePath = "/" + relative;
            }
            else if (!string.IsNullOrWhiteSpace(form.ResumePath))
            {
                // لو عندك مسار محفوظ مسبقًا في البروفايل
                resumePath = form.ResumePath;
            }

            var dto = new CreateOrderRequestDto
            {
                JobId = form.JobId,
                ResumePath = resumePath,
                CoverLetter = form.CoverLetter
            };

            try
            {
                var result = await _orderService.SubmitOrderAsync(userId, dto);
                return Ok(ApiResponse<OrderDetailDto>.Ok(result));
            }
            catch (InvalidOperationException ex) when (ex.Message == "ALREADY_APPLIED")
            {
                // 409: تعارض (مستخدم حاول يقدّم مرّة ثانية)
                return Conflict(ApiResponse<string>.Fail("You already applied to this job."));
            }
        }

        // ===================== استعلامات =====================

        [HttpGet("{orderId:int}")]
        public async Task<IActionResult> GetOrderById(int orderId)
        {
            var data = await _orderService.GetOrderByIdAsync(orderId);
            if (data == null) return NotFound(ApiResponse<string>.Fail("Order not found."));
            return Ok(ApiResponse<OrderDetailDto>.Ok(data));
        }

        [HttpGet("job/{jobId:int}")]
        [AllowAnonymous] // غيّريها لو حابة
        public async Task<IActionResult> GetOrdersByJobId(int jobId)
        {
            var list = await _orderService.GetOrdersByJobIdAsync(jobId);
            return Ok(ApiResponse<List<OrderSummaryDto>>.Ok(list));
        }

        [HttpGet("company/{companyId:int}")]
        public async Task<IActionResult> GetOrdersByCompanyId(int companyId)
        {
            var list = await _orderService.GetOrdersByCompanyIdAsync(companyId);
            return Ok(ApiResponse<List<OrderSummaryDto>>.Ok(list));
        }

        // طلبات المستخدم الحالي
        [HttpGet("user/me")]
        public async Task<IActionResult> GetMyOrders()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return Unauthorized(ApiResponse<string>.Fail("Invalid or missing user id in token."));

            var list = await _orderService.GetOrdersByUserIdAsync(userId);
            return Ok(ApiResponse<IEnumerable<OrderSummaryDto>>.Ok(list));
        }

        // ✅ جديد: هل المستخدم الحالي قدّم على وظيفة معيّنة؟
        [HttpGet("job/{jobId:int}/has-applied")]
        public async Task<IActionResult> HasAppliedToJob(int jobId)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return Unauthorized(ApiResponse<string>.Fail("Invalid or missing user id in token."));

            var has = await _orderService.HasAppliedAsync(userId, jobId);
            return Ok(ApiResponse<bool>.Ok(has));
        }

        // ✅ جديد: جميع الوظائف التي قدّم لها المستخدم الحالي (لتعطيل أزرار "تقديم")
        [HttpGet("user/me/applied-ids")]
        public async Task<IActionResult> GetMyAppliedJobIds()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return Unauthorized(ApiResponse<string>.Fail("Invalid or missing user id in token."));

            var ids = await _orderService.GetAppliedJobIdsAsync(userId);
            return Ok(ApiResponse<List<int>>.Ok(ids));
        }

        // ===================== تحديث/سحب =====================

        [HttpPut("{orderId:int}/status")]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, [FromBody] UpdateOrderStatusRequestDto dto)
        {
            var ok = await _orderService.UpdateOrderStatusAsync(orderId, dto);
            if (!ok) return NotFound(ApiResponse<string>.Fail("Order not found."));
            return Ok(ApiResponse<string>.Ok("Status updated."));
        }
        [HttpDelete("{orderId:int}")]
        public async Task<IActionResult> WithdrawOrder(int orderId)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return Unauthorized();

            // 1) موجود؟
            var dto = await _orderService.GetOrderByIdAsync(orderId);
            if (dto == null)
                return NotFound(); // 404: الطلب غير موجود

            // 2) ملكية؟
            if (dto.UserId != userId)
                return Forbid();   // 403: ليس لك حق حذف هذا الطلب

            // 3) منطق منع الحذف (اختياري): لا تحذف طلب تم التوظيف عليه
            if (string.Equals(dto.OrderStatus, "Hired", StringComparison.OrdinalIgnoreCase))
                return Conflict(new { message = "لا يمكن إلغاء طلب بعد إتمام التوظيف." }); // 409

            // 4) احذف
            var success = await _orderService.WithdrawOrderAsync(userId, orderId); // ← هذا يحذف في المستودع
            if (!success) return NotFound(); // احتياط

            return NoContent(); // 204
        }


    }
}
