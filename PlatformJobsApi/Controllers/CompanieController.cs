using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.DTOs.Role;
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;
using System.Security.Claims;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // افتراضيًا يتطلب auth، وسنطبّق Policies على إجراءات الإدارة
    public class CompanieController : ControllerBase
    {
        private readonly ICompanyService _companyService;
        private readonly IRoleService _roleService;

        public CompanieController(ICompanyService companyService, IRoleService roleService)
        {
            _companyService = companyService;
            _roleService = roleService;
        }

        private int? GetCurrentUserId()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            return int.TryParse(idClaim?.Value, out var id) ? id : null;
        }

        // ===== Companies =====

        // متاح للعموم (صفحة الشركة العامة)
        [HttpGet("{companyId:int}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<CompanyDetailDto>>> GetCompanyById([FromRoute] int companyId)
        {
            var company = await _companyService.GetCompanyByIdAsync(companyId);
            if (company is null)
                return NotFound(ApiResponse<CompanyDetailDto>.Fail("Company not found"));
            return Ok(ApiResponse<CompanyDetailDto>.Ok(company));
        }

        // تحديث بيانات الشركة — المسموح: Owner/Recruiter/HR
        [HttpPut("{companyId:int}")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult<ApiResponse<CompanyDetailDto>>> UpdateCompany(
            int companyId, [FromBody] UpdateCompanyDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
                return Unauthorized(ApiResponse<CompanyDetailDto>.Fail("Unauthorized"));

            try
            {
                var updated = await _companyService.UpdateCompanyAsync(companyId, dto, userId.Value);
                if (updated is null)
                    return NotFound(ApiResponse<CompanyDetailDto>.Fail("Company not found"));

                return Ok(ApiResponse<CompanyDetailDto>.Ok(updated, "Company updated"));
            }
            catch (ArgumentException ex) { return BadRequest(ApiResponse<CompanyDetailDto>.Fail(ex.Message)); }
            catch (InvalidOperationException ex) { return BadRequest(ApiResponse<CompanyDetailDto>.Fail(ex.Message)); }
            catch (UnauthorizedAccessException) { return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<CompanyDetailDto>.Fail("Forbidden")); }
        }

        // ===== Team =====

        [HttpGet("{companyId:int}/team")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult<ApiResponse<IEnumerable<CompanyTeamMemberDto>>>> GetCompanyTeam(int companyId)
        {
            var team = await _companyService.GetCompanyTeamAsync(companyId);
            if (team is null)
                return NotFound(ApiResponse<IEnumerable<CompanyTeamMemberDto>>.Fail("Company not found"));
            return Ok(ApiResponse<IEnumerable<CompanyTeamMemberDto>>.Ok(team));
        }

        [HttpPost("{companyId:int}/team")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult> AddCompanyMember(int companyId, [FromBody] AddCompanyUserDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized();

            try
            {
                var ok = await _companyService.AddCompanyUserAsync(companyId, dto, userId.Value);
                if (!ok) return NotFound();
                return NoContent();
            }
            catch (ArgumentException ex) { return BadRequest(ex.Message); }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
            catch (UnauthorizedAccessException) { return Forbid(); }
        }

        [HttpPut("{companyId:int}/team/{companyUserId:int}")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult> UpdateCompanyMember(
            int companyId, int companyUserId, [FromBody] UpdateCompanyUserRoleDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized();

            try
            {
                var ok = await _companyService.UpdateCompanyUserAsync(companyId, companyUserId, dto, userId.Value);
                if (!ok) return NotFound();
                return NoContent();
            }
            catch (ArgumentException ex) { return BadRequest(ex.Message); }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
            catch (UnauthorizedAccessException) { return Forbid(); }
        }

        [HttpDelete("{companyId:int}/team/{companyUserId:int}")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult> RemoveCompanyMember(int companyId, int companyUserId)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
                return StatusCode(StatusCodes.Status401Unauthorized, ApiResponse<object>.Fail("Unauthorized"));

            try
            {
                var removed = await _companyService.RemoveCompanyUserAsync(companyId, companyUserId, userId.Value);
                if (!removed)
                    return NotFound(ApiResponse<object>.Fail("Team member not found"));
                return NoContent();
            }
            catch (UnauthorizedAccessException)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<object>.Fail("Forbidden"));
            }
        }

        [HttpGet("{companyId:int}/team/paged")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult<ApiResponse<PagedResult<CompanyTeamMemberDto>>>> GetCompanyTeamPaged(
            int companyId, int pageIndex = 1, int pageSize = 10, string? search = null,
            string sortBy = "JoinedAt", string sortDir = "desc")
        {
            var paged = await _companyService.GetCompanyTeamPagedAsync(companyId, pageIndex, pageSize, search, sortBy, sortDir);
            if (paged is null)
                return NotFound(ApiResponse<PagedResult<CompanyTeamMemberDto>>.Fail("Company not found"));
            return Ok(ApiResponse<PagedResult<CompanyTeamMemberDto>>.Ok(paged));
        }

        [HttpGet("{companyId:int}/team/{userId:int}/profile")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetCompanyUserProfile(int companyId, int userId)
        {
            var actorId = GetCurrentUserId();
            if (actorId is null)
                return Unauthorized(ApiResponse<UserProfileDto>.Fail("Unauthorized"));

            try
            {
                var profile = await _companyService.GetCompanyUserProfileAsync(companyId, userId, actorId.Value);
                if (profile is null)
                    return NotFound(ApiResponse<UserProfileDto>.Fail("Profile not found or user not in this company"));

                return Ok(ApiResponse<UserProfileDto>.Ok(profile));
            }
            catch (UnauthorizedAccessException)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<UserProfileDto>.Fail("Forbidden"));
            }
        }

        [HttpGet("{companyId:int}/team/count")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult<ApiResponse<int>>> GetCompanyTeamCount(int companyId)
        {
            var count = await _companyService.GetCompanyTeamCountAsync(companyId);
            if (count is null)
                return NotFound(ApiResponse<int>.Fail("Company not found"));
            return Ok(ApiResponse<int>.Ok(count.Value));
        }

        [HttpGet("{companyId:int}/roles")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult<ApiResponse<List<RoleOptionDto>>>> GetCompanyRoles(int companyId)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
                return Unauthorized(ApiResponse<List<RoleOptionDto>>.Fail("Unauthorized"));

            var roles = await _roleService.GetCompanyAssignableRolesAsync(companyId, userId.Value);
            return Ok(ApiResponse<List<RoleOptionDto>>.Ok(roles.ToList()));
        }

        [HttpPost("{companyId:int}/logo")]
        [Authorize(Policy = "CompanyManagerOnly")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(5_000_000)]
        public async Task<ActionResult<ApiResponse<CompanyDetailDto>>> UploadLogo(int companyId, IFormFile file)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
                return StatusCode(StatusCodes.Status401Unauthorized, ApiResponse<CompanyDetailDto>.Fail("Unauthorized"));

            if (file == null || file.Length == 0)
                return BadRequest(ApiResponse<CompanyDetailDto>.Fail("No file uploaded."));

            try
            {
                var updated = await _companyService.UpdateCompanyLogoAsync(companyId, file, userId.Value);
                if (updated is null)
                    return NotFound(ApiResponse<CompanyDetailDto>.Fail("Company not found"));

                return Ok(ApiResponse<CompanyDetailDto>.Ok(updated, "Logo updated"));
            }
            catch (ArgumentException ex) { return BadRequest(ApiResponse<CompanyDetailDto>.Fail(ex.Message)); }
            catch (UnauthorizedAccessException) { return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<CompanyDetailDto>.Fail("Forbidden")); }
        }

        [HttpGet("{companyId:int}/applications/count")]
        [Authorize(Policy = "CompanyManagerOnly")]
        public async Task<ActionResult<ApiResponse<int>>> GetCompanyApplicationsCount(int companyId)
        {
            var count = await _companyService.GetCompanyApplicationsCountAsync(companyId);
            if (count is null)
                return NotFound(ApiResponse<int>.Fail("Company not found"));
            return Ok(ApiResponse<int>.Ok(count.Value));
        }
    }
}
