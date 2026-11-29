using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orders;
        public OrdersController(IOrderService orders) { _orders = orders; }

        private int CurrentUserId => User.GetUserId() ?? 0;

        // ================= مستخدم (باحث عن عمل) =================
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<OrderDetailDto>> Submit([FromBody] CreateOrderRequestDto dto)
        {
            if (CurrentUserId == 0) return Unauthorized();
            var detail = await _orders.SubmitOrderAsync(CurrentUserId, dto);
            return CreatedAtAction(nameof(GetDetail), new { orderId = detail.OrderId }, detail);
        }

        [HttpGet("{orderId:int}")]
        [Authorize]
        public async Task<ActionResult<OrderDetailDto>> GetDetail(int orderId)
        {
            if (CurrentUserId == 0) return Unauthorized();
            var detail = await _orders.GetOrderDetailAsync(orderId, CurrentUserId);
            return detail == null ? NotFound() : Ok(detail);
        }

        [HttpGet("me/summaries")]
        [Authorize]
        public Task<List<OrderSummaryDto>> GetMySummaries() =>
            _orders.GetUserSummariesAsync(CurrentUserId);

        [HttpGet("me/stats")]
        [Authorize]
        public Task<UserOrderStatsDto> GetMyStats() =>
            _orders.GetUserStatsAsync(CurrentUserId);

        [HttpDelete("me/{orderId:int}")]
        [Authorize]
        public async Task<IActionResult> DeleteOwn(int orderId)
        {
            var ok = await _orders.DeleteOwnOrderAsync(CurrentUserId, orderId);
            return ok ? NoContent() : NotFound();
        }

        [HttpGet("me/has-applied")]
        public async Task<ActionResult<object>> HasApplied([FromQuery] int jobId)
        {
            if (jobId <= 0) return BadRequest(new { message = "INVALID_JOB_ID" });
            var userId = CurrentUserId;
            if (userId == 0) return Unauthorized(new { message = "NO_USER" });
            var applied = await _orders.HasAppliedAsync(userId, jobId);
            return Ok(new { applied });
        }

        // ================= الشركة (مسؤولو الشركة) =================
        [HttpGet("company/{companyId:int}/summaries")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public Task<List<OrderSummaryDto>> GetCompanySummaries(int companyId, [FromQuery] string? status = null) =>
            _orders.GetCompanySummariesAsync(companyId, status);

        [HttpGet("company/{companyId:int}/stats")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public Task<CompanyOrderStatsDto> GetCompanyStats(int companyId) =>
            _orders.GetCompanyStatsAsync(companyId);

        [HttpPut("company/{companyId:int}/orders/{orderId:int}/under-review")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<IActionResult> SetUnderReview(int companyId, int orderId, [FromBody] UpdateNoteDto? body)
        {
            if (CurrentUserId == 0) return Unauthorized();
            var ok = await _orders.SetUnderReviewAsync(companyId, orderId, CurrentUserId, body?.Note);
            return ok ? NoContent() : NotFound();
        }

        [HttpPut("company/{companyId:int}/orders/{orderId:int}/schedule-interview")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<IActionResult> ScheduleInterview(int companyId, int orderId, [FromBody] ScheduleInterviewDto body)
        {
            if (CurrentUserId == 0) return Unauthorized();
            var ok = await _orders.ScheduleInterviewAsync(companyId, orderId, CurrentUserId, body.InterviewAt, body.Note);
            return ok ? NoContent() : NotFound();
        }

        [HttpPut("company/{companyId:int}/orders/{orderId:int}/hire")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<IActionResult> MarkHired(int companyId, int orderId, [FromBody] MarkHiredDto body)
        {
            if (CurrentUserId == 0) return Unauthorized();
            try
            {
                var ok = await _orders.MarkHiredAsync(companyId, orderId, CurrentUserId, body.HiredForJobId, body.Note);
                return ok ? NoContent() : NotFound();
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
        }

        [HttpPut("company/{companyId:int}/orders/{orderId:int}/reject")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<IActionResult> MarkRejected(int companyId, int orderId, [FromBody] UpdateNoteDto? body)
        {
            if (CurrentUserId == 0) return Unauthorized();
            var ok = await _orders.MarkRejectedAsync(companyId, orderId, CurrentUserId, body?.Note);
            return ok ? NoContent() : NotFound();
        }

        [HttpPut("company/{companyId:int}/orders/{orderId:int}/note")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<IActionResult> UpdateNote(int companyId, int orderId, [FromBody] UpdateNoteDto body)
        {
            var ok = await _orders.UpdateNoteAsync(companyId, orderId, body.Note);
            return ok ? NoContent() : NotFound();
        }
    }
}
