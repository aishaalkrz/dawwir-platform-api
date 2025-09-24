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
    [Authorize] // افتراضيًا كل الأكشنات تتطلب توكن، ونستثني ما نريده بـ [AllowAnonymous]
    public class JobController : ControllerBase
    {
        private readonly IJobService _jobService;

        public JobController(IJobService jobService)
        {
            _jobService = jobService;
        }

        [HttpPost("{companyId}")]
        public async Task<IActionResult> CreateJob(int companyId, [FromBody] CreateJobRequestDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ApiResponse<string>.Fail("Invalid payload."));

                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(userIdStr))
                    return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));
                int userId = int.Parse(userIdStr);

                var result = await _jobService.CreateJobAsync(userId, companyId, dto);
                return Ok(ApiResponse<JobDetailDto>.Ok(result));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(ex.Message));
            }
            catch (ArgumentException ex) // <— مهم
            {
                return BadRequest(ApiResponse<string>.Fail(ex.Message));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<string>.Fail("Something went wrong: " + ex.Message));
            }
        }

        [HttpGet("~/api/companies/{companyId}/jobs")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCompanyJobs(int companyId, [FromQuery] JobQuery q)
        {
            var result = await _jobService.GetCompanyJobsAsync(companyId, q);
            return Ok(ApiResponse<PagedResult<JobSummaryDto>>.Ok(result));
        }



        // عرض وظيفة محددة (عام)
        [HttpGet("{jobId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetJobById(int jobId)
        {
            var job = await _jobService.GetJobByIdAsync(jobId);
            if (job == null)
                return NotFound(ApiResponse<string>.Fail("Job not found."));

            return Ok(ApiResponse<JobDetailDto>.Ok(job));
        }

        // تحديث وظيفة (مطلوب توكن)
        [HttpPut("{jobId}")]
        public async Task<IActionResult> UpdateJob(int jobId, [FromBody] UpdateJobRequestDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse<string>.Fail("Invalid payload."));

            if (jobId != dto.JobId)
                return BadRequest(ApiResponse<string>.Fail("Mismatched job ID."));

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userIdStr))
                return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));
            int ownerUserId = int.Parse(userIdStr);

            try
            {
                var result = await _jobService.UpdateJobAsync(jobId, ownerUserId, dto);
                if (!result)
                    return NotFound(ApiResponse<string>.Fail("Job not found or not authorized."));

                return Ok(ApiResponse<string>.Ok("Job updated successfully."));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(ex.Message));
            }
        }

        // حذف وظيفة (مطلوب توكن)
        [HttpDelete("{jobId}")]
        public async Task<IActionResult> DeleteJob(int jobId)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userIdStr))
                return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));
            int ownerUserId = int.Parse(userIdStr);

            try
            {
                var result = await _jobService.DeleteJobAsync(jobId, ownerUserId);
                if (!result)
                    return NotFound(ApiResponse<string>.Fail("Job not found or not authorized."));

                return Ok(ApiResponse<string>.Ok("Job deleted successfully."));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(ex.Message));
            }
        }

        // تغيير حالة وظيفة (مطلوب توكن)
        [HttpPatch("{jobId}/status")]
        public async Task<IActionResult> UpdateJobStatus(int jobId, [FromBody] UpdateJobStatusDto dto)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userIdStr))
                return Unauthorized(ApiResponse<string>.Fail("Invalid token: missing user id."));
            int ownerUserId = int.Parse(userIdStr);

            try
            {
                var updated = await _jobService.UpdateJobStatusAsync(jobId, ownerUserId, dto);
                if (!updated)
                    return NotFound(ApiResponse<string>.Fail("Job not found or not authorized."));

                return Ok(ApiResponse<string>.Ok("Job status updated successfully."));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(ex.Message));
            }
        }

        [HttpGet("search")]
        [AllowAnonymous]
        public async Task<IActionResult> SearchJobs([FromQuery] JobSearchDto filter)
        {
            var jobs = await _jobService.SearchJobsAsync(filter);
            return Ok(ApiResponse<List<JobSummaryDto>>.Ok(jobs));
        }

 
        [HttpGet("latest")]
        [AllowAnonymous]
        public async Task<IActionResult> GetLatestJobs([FromQuery] int count = 8)
        {
            if (count <= 0 || count > 100) count = 20; 
            var jobs = await _jobService.GetLatestJobsAsync(count);
            return Ok(ApiResponse<List<JobSummaryDto>>.Ok(jobs));
        }

    }
}
