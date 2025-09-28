using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.DTOs.Role;
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services;
using PlatformJobsApi.Services.Interfaces;
using System.Security.Claims;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CompanieController : ControllerBase
    {
        private readonly ICompanyService _companyService;
        private readonly IRoleService _roleService;

        public CompanieController(ICompanyService companyService, IRoleService roleService)
        {
            _companyService = companyService;
            _roleService = roleService;
        }

        // ===== Helpers =====
        private int? GetCurrentUserId()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (idClaim == null) return null;
            return int.TryParse(idClaim.Value, out var id) ? id : null;
        }

        // ===== Companies =====

       
        // GET: /api/companie/{companyId}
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

        // PUT: /api/companie/{companyId}
        [HttpPut("{companyId:int}")]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<CompanyDetailDto>>> UpdateCompany(
            [FromRoute] int companyId,
            [FromBody] UpdateCompanyDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
                return StatusCode(StatusCodes.Status401Unauthorized, ApiResponse<CompanyDetailDto>.Fail("Unauthorized"));

            try
            {
                var updated = await _companyService.UpdateCompanyAsync(companyId, dto, userId.Value);
                if (updated is null)
                    return NotFound(ApiResponse<CompanyDetailDto>.Fail("Company not found"));

                return Ok(ApiResponse<CompanyDetailDto>.Ok(updated, "Company updated"));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponse<CompanyDetailDto>.Fail(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<CompanyDetailDto>.Fail(ex.Message));
            }
            catch (UnauthorizedAccessException)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<CompanyDetailDto>.Fail("Forbidden"));
            }
        }

        // ===== Team =====

        // GET: /api/companie/{companyId}/team
        [HttpGet("{companyId:int}/team")]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<CompanyTeamMemberDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<CompanyTeamMemberDto>>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<IEnumerable<CompanyTeamMemberDto>>>> GetCompanyTeam([FromRoute] int companyId)
        {
            var team = await _companyService.GetCompanyTeamAsync(companyId);
            if (team is null)
                return NotFound(ApiResponse<IEnumerable<CompanyTeamMemberDto>>.Fail("Company not found"));

            return Ok(ApiResponse<IEnumerable<CompanyTeamMemberDto>>.Ok(team));
        }

        // POST: /api/companie/{companyId}/team
        // يرجع 204 No Content بدون body
        [HttpPost("{companyId:int}/team")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> AddCompanyMember([FromRoute] int companyId, [FromBody] AddCompanyUserDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized();

            try
            {
                var ok = await _companyService.AddCompanyUserAsync(companyId, dto, userId.Value);
                if (!ok) return NotFound();
                return NoContent(); // 204
            }
            catch (ArgumentException ex) { return BadRequest(ex.Message); }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
            catch (UnauthorizedAccessException) { return Forbid(); }
        }

        // DELETE: /api/companie/{companyId}/team/{companyUserId}
        [HttpDelete("{companyId:int}/team/{companyUserId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult> RemoveCompanyMember([FromRoute] int companyId, [FromRoute] int companyUserId)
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
        // تعديل دور عضو في الشركة

        // PUT: /api/companie/{companyId}/team/{companyUserId}
        [HttpPut("{companyId:int}/team/{companyUserId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> UpdateCompanyMember(
            [FromRoute] int companyId,
            [FromRoute] int companyUserId,
            [FromBody] UpdateCompanyUserRoleDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized();

            try
            {
                var ok = await _companyService.UpdateCompanyUserAsync(companyId, companyUserId, dto, userId.Value);
                if (!ok) return NotFound();   // الشركة أو العضو غير موجود
                return NoContent();           // 204
            }
            catch (ArgumentException ex) { return BadRequest(ex.Message); }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
            catch (UnauthorizedAccessException) { return Forbid(); }
        }


        // GET: /api/companie/{companyId}/team/paged
        [HttpGet("{companyId:int}/team/paged")]
        [ProducesResponseType(typeof(ApiResponse<PagedResult<CompanyTeamMemberDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<PagedResult<CompanyTeamMemberDto>>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<PagedResult<CompanyTeamMemberDto>>>> GetCompanyTeamPaged(
            [FromRoute] int companyId,
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] string sortBy = "JoinedAt",
            [FromQuery] string sortDir = "desc")
        {
            var paged = await _companyService.GetCompanyTeamPagedAsync(companyId, pageIndex, pageSize, search, sortBy, sortDir);
            if (paged is null)
                return NotFound(ApiResponse<PagedResult<CompanyTeamMemberDto>>.Fail("Company not found"));

            return Ok(ApiResponse<PagedResult<CompanyTeamMemberDto>>.Ok(paged));
        }
        // الحصول على بروفايل مستخدم معين في شركة
        // GET: /api/companie/{companyId}/team/{userId}/profile
        [HttpGet("{companyId:int}/team/{userId:int}/profile")]
        [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetCompanyUserProfile(
            [FromRoute] int companyId, [FromRoute] int userId)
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



        // GET: /api/companie/{companyId}/team/count
        [HttpGet("{companyId:int}/team/count")]
        [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<int>>> GetCompanyTeamCount([FromRoute] int companyId)
        {
            var count = await _companyService.GetCompanyTeamCountAsync(companyId);
            if (count is null)
                return NotFound(ApiResponse<int>.Fail("Company not found"));

            return Ok(ApiResponse<int>.Ok(count.Value));
        }


        [HttpGet("{companyId:int}/roles")]
        [ProducesResponseType(typeof(ApiResponse<List<RoleOptionDto>>), StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<List<RoleOptionDto>>>> GetCompanyRoles(int companyId)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
                return Unauthorized(ApiResponse<List<RoleOptionDto>>.Fail("Unauthorized"));

            var roles = await _roleService.GetCompanyAssignableRolesAsync(companyId, userId.Value);
            return Ok(ApiResponse<List<RoleOptionDto>>.Ok(roles.ToList()));
        }
        [HttpPost("{companyId:int}/logo")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(5_000_000)] // حد 5MB
        public async Task<ActionResult<ApiResponse<CompanyDetailDto>>> UploadLogo(
    [FromRoute] int companyId,
    IFormFile file)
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
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponse<CompanyDetailDto>.Fail(ex.Message));
            }
            catch (UnauthorizedAccessException)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<CompanyDetailDto>.Fail("Forbidden"));
            }
        }

    }
}
