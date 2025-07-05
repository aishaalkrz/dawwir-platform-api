using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Jobs;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/jobs")]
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
                // ❗ مؤقتًا سنستخدم UserId ثابت (حتى يتم استخراج الـ UserId من JWT لاحقًا)
                int userId = 1; // TODO: Extract from token (User.Identity)

                var result = await _jobService.CreateJobAsync(userId, companyId, dto);
                return Ok(ApiResponse<JobDetailDto>.Ok(result));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<string>.Fail(ex.Message));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<string>.Fail("Something went wrong: " + ex.Message));
            }
        }

        [HttpGet("~/api/companies/{companyId}/jobs")]

        public async Task<IActionResult> GetCompanyJobs(int companyId)
        {
            var jobs = await _jobService.GetCompanyJobsAsync(companyId);
            return Ok(ApiResponse<List<JobSummaryDto>>.Ok(jobs));
        }

        [HttpGet("{jobId}")]
        public async Task<IActionResult> GetJobById(int jobId)
        {
            var job = await _jobService.GetJobByIdAsync(jobId);
            if (job == null)
                return NotFound(ApiResponse<string>.Fail("Job not found."));

            return Ok(ApiResponse<JobDetailDto>.Ok(job));
        }

        [HttpPut("{jobId}")]
        public async Task<IActionResult> UpdateJob(int jobId, [FromBody] UpdateJobRequestDto dto)
        {
            // تأكيد تطابق الـ id في الرابط والجسم
            if (jobId != dto.JobId)
                return BadRequest(ApiResponse<string>.Fail("Mismatched job ID."));

            // استخراج userId من التوكن (لاحقًا يجب ربطه بـ JwtClaims)
            int ownerUserId = 1; // مؤقتًا

            var result = await _jobService.UpdateJobAsync(jobId, ownerUserId, dto);
            if (!result)
                return NotFound(ApiResponse<string>.Fail("Job not found or not authorized."));

            return Ok(ApiResponse<string>.Ok("Job updated successfully."));
        }

        [HttpDelete("{jobId}")]
        public async Task<IActionResult> DeleteJob(int jobId)
        {
            int ownerUserId = 1; // ❗ مؤقتًا من التوكن لاحقًا

            var result = await _jobService.DeleteJobAsync(jobId, ownerUserId);
            if (!result)
                return NotFound(ApiResponse<string>.Fail("Job not found or not authorized."));

            return Ok(ApiResponse<string>.Ok("Job deleted successfully."));
        }

        [HttpPatch("{jobId}/status")]
        public async Task<IActionResult> UpdateJobStatus(int jobId, [FromBody] UpdateJobStatusDto dto)
        {
            int ownerUserId = 1; // ❗ لاحقًا استخرج من JWT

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
        public async Task<IActionResult> SearchJobs([FromQuery] JobSearchDto filter)
        {
            var jobs = await _jobService.SearchJobsAsync(filter);
            return Ok(ApiResponse<List<JobSummaryDto>>.Ok(jobs));
        }




    }
}
