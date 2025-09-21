// Controllers/SkillsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Lookups;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/skills")]
    public class SkillsController : ControllerBase
    {
        private readonly ISkillService _svc;
        public SkillsController(ISkillService svc) => _svc = svc;

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Search([FromQuery] string? q = null, [FromQuery] int take = 20)
        {
            var data = await _svc.SearchAsync(q ?? "", take);
            return Ok(ApiResponse<List<SkillDto>>.Ok(data));
        }
        [HttpPost("ensure")]
        [Authorize]
        public async Task<IActionResult> Ensure([FromBody] EnsureNamesRequest body)
        {
            var names = body?.Names ?? new();
            var data = await _svc.EnsureAsync(names);
            return Ok(ApiResponse<List<SkillDto>>.Ok(data));
        }

    }
}
