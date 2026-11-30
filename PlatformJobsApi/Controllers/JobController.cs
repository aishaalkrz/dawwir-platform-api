using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Jobs;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;
using System.Security.Claims;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/jobs")]
    [Authorize] // افتراضيًا محمي؛ سنسمح بالعام عبر [AllowAnonymous] حيث يلزم
    public class JobController : ControllerBase
    {
        private readonly IJobService _jobService;

        public JobController(IJobService jobService)
        {
            _jobService = jobService;
        }

        // ===== Helpers =====
        private int? GetCurrentUserId()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(userIdStr, out var id) ? id : (int?)null;
        }

        private async Task<HashSet<int>> GetSavedIdsForCurrentUserOrEmpty()
        {
            var uid = GetCurrentUserId();
            return uid is null
                ? new HashSet<int>()
                : await _jobService.GetSavedJobIdsForUserAsync(uid.Value);
        }

        // ===== Create =====
        [HttpPost("{companyId}")]
        [Authorize] // ⬅️ يتطلب صلاحية إدارة الشركة
        public async Task<IActionResult> CreateJob(int companyId, [FromBody] CreateJobRequestDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ApiResponse<string>.Fail("Invalid payload."));

                var uid = GetCurrentUserId();
                if (uid is null)
                    return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));

                var result = await _jobService.CreateJobAsync(uid.Value, companyId, dto);
                return Ok(ApiResponse<JobDetailDto>.Ok(result));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext)));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext)));
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(500, ApiResponse<string>.Fail("Unexpected server error."));
            }
        }

        // ===== Company Jobs (paged) =====
        [HttpGet("~/api/companies/{companyId}/jobs")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCompanyJobs(int companyId, [FromQuery] JobQuery q)
        {
            var result = await _jobService.GetCompanyJobsAsync(companyId, q);

            var savedIds = await GetSavedIdsForCurrentUserOrEmpty();
            foreach (var it in result.Items) it.IsSaved = savedIds.Contains(it.JobId);

            return Ok(ApiResponse<PagedResult<JobSummaryDto>>.Ok(result));
        }

        [HttpGet("{jobId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetJobById(int jobId)
        {
            var viewerUserId = GetCurrentUserId();
            var job = await _jobService.GetJobByIdAsync(jobId, viewerUserId);
            if (job == null)
                return NotFound(ApiResponse<string>.Fail("Job not found."));

            var savedIds = await GetSavedIdsForCurrentUserOrEmpty();
            job.IsSaved = savedIds.Contains(jobId);

            return Ok(ApiResponse<JobDetailDto>.Ok(job));
        }

        // ===== Update =====
        [HttpPut("{jobId}")]
        [Authorize] // ⬅️ يتطلب صلاحية إدارة الشركة (تأكد أن البوليسي يعرف الشركة من jobId)
        public async Task<IActionResult> UpdateJob(int jobId, [FromBody] UpdateJobRequestDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse<string>.Fail("Invalid payload."));
            if (jobId != dto.JobId)
                return BadRequest(ApiResponse<string>.Fail("Mismatched job ID."));

            var uid = GetCurrentUserId();
            if (uid is null)
                return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));

            try
            {
                var ok = await _jobService.UpdateJobAsync(jobId, uid.Value, dto);
                if (!ok)
                    return NotFound(ApiResponse<string>.Fail("Job not found or not authorized."));
                return Ok(ApiResponse<string>.Ok("Job updated successfully."));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext)));
            }
        }

        // ===== Delete =====
        [HttpDelete("{jobId}")]
        [Authorize] // ⬅️
        public async Task<IActionResult> DeleteJob(int jobId)
        {
            var uid = GetCurrentUserId();
            if (uid is null)
                return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));

            try
            {
                var ok = await _jobService.DeleteJobAsync(jobId, uid.Value);
                if (!ok)
                    return NotFound(ApiResponse<string>.Fail("Job not found or not authorized."));
                return Ok(ApiResponse<string>.Ok("Job deleted successfully."));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext)));
            }
        }

        // ===== Update Status =====
        [HttpPatch("{jobId}/status")]
        [Authorize] // ⬅️
        public async Task<IActionResult> UpdateJobStatus(int jobId, [FromBody] UpdateJobStatusDto dto)
        {
            var uid = GetCurrentUserId();
            if (uid is null)
                return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));

            try
            {
                var ok = await _jobService.UpdateJobStatusAsync(jobId, uid.Value, dto);
                if (!ok)
                    return NotFound(ApiResponse<string>.Fail("Job not found or not authorized."));
                return Ok(ApiResponse<string>.Ok("Job status updated successfully."));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext)));
            }
        }

        [HttpGet("search")]
        [AllowAnonymous]
        public async Task<IActionResult> SearchJobs([FromQuery] JobSearchDto filter, [FromQuery] bool excludeOwned = true)
        {
            var viewerUserId = GetCurrentUserId();
            var jobs = await _jobService.SearchJobsAsync(filter, viewerUserId, excludeOwned);

            var savedIds = await GetSavedIdsForCurrentUserOrEmpty();
            foreach (var j in jobs) j.IsSaved = savedIds.Contains(j.JobId);

            return Ok(ApiResponse<List<JobSummaryDto>>.Ok(jobs));
        }

        [HttpGet("latest")]
        [AllowAnonymous]
        public async Task<IActionResult> GetLatestJobs([FromQuery] int count = 8, [FromQuery] bool excludeOwned = true)
        {
            if (count <= 0 || count > 100) count = 20;

            var viewerUserId = GetCurrentUserId();
            var jobs = await _jobService.GetLatestJobsAsync(count, viewerUserId, excludeOwned);

            var savedIds = await GetSavedIdsForCurrentUserOrEmpty();
            foreach (var j in jobs) j.IsSaved = savedIds.Contains(j.JobId);

            return Ok(ApiResponse<List<JobSummaryDto>>.Ok(jobs));
        }

        // ===== Save / Unsave (DB) =====
        [HttpPost("{jobId}/save")]
        public async Task<IActionResult> SaveJob(int jobId)
        {
            var uid = GetCurrentUserId();
            if (uid is null)
                return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));

            await _jobService.SaveJobForUserAsync(uid.Value, jobId);
            return Ok(ApiResponse<string>.Ok("Saved"));
        }

        [HttpDelete("{jobId}/save")]
        public async Task<IActionResult> UnsaveJob(int jobId)
        {
            var uid = GetCurrentUserId();
            if (uid is null)
                return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));

            await _jobService.UnsaveJobForUserAsync(uid.Value, jobId);
            return Ok(ApiResponse<string>.Ok("Un-saved"));
        }

        // ===== My Saved (Jobs + Ids) =====
        [HttpGet("~/api/users/me/saved-jobs")]
        public async Task<IActionResult> GetMySavedJobs()
        {
            var uid = GetCurrentUserId();
            if (uid is null)
                return Unauthorized(ApiResponse<string>.Fail("Invalid token"));

            var jobs = await _jobService.GetSavedJobsForUserAsync(uid.Value);
            foreach (var j in jobs) j.IsSaved = true;

            return Ok(ApiResponse<List<JobSummaryDto>>.Ok(jobs));
        }

        [HttpGet("~/api/users/me/saved-ids")]
        public async Task<IActionResult> GetMySavedIds()
        {
            var uid = GetCurrentUserId();
            if (uid is null)
                return Unauthorized(ApiResponse<string>.Fail("Invalid token"));

            var ids = await _jobService.GetSavedJobIdsForUserAsync(uid.Value);
            return Ok(ApiResponse<List<int>>.Ok(ids.ToList()));
        }
    }
}
