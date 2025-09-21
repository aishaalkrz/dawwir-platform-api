using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Lookups;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/job-categories")]
    public class JobCategoriesController : ControllerBase
    {
        private readonly IJobCategoryService _svc;
        public JobCategoriesController(IJobCategoryService svc) => _svc = svc;

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var data = await _svc.GetAllAsync(); // List<JobCategoryDto>
            return Ok(ApiResponse<List<JobCategoryDto>>.Ok(data));
        }

        [HttpGet("search")]
        [AllowAnonymous]
        public async Task<IActionResult> Search([FromQuery] string? q = null, [FromQuery] int take = 20)
        {
            var data = await _svc.SearchAsync(q ?? "", take);
            return Ok(ApiResponse<List<JobCategoryDto>>.Ok(data));
        }

        [HttpPost("ensure")]
        [Authorize]
        public async Task<IActionResult> Ensure([FromBody] EnsureNamesRequest body)
        {
            var names = body?.Names ?? new();
            var data = await _svc.EnsureAsync(names);
            return Ok(ApiResponse<List<JobCategoryDto>>.Ok(data));
        }
    }
}
