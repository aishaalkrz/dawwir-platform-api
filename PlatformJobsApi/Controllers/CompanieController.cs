using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CompanieController : ControllerBase
    {
        private readonly ICompanyService _companyService;

        public CompanieController(ICompanyService companyService)
        {
            _companyService = companyService;
        }
        // POST /api/companie
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ApiResponse<CompanyDetailDto>>> CreateCompany([FromBody] CreateCompanyRequestDto dto)
        {
            var actorUserId = User.GetUserId();
            try
            {
                var created = await _companyService.CreateCompanyAsync(dto, actorUserId);

                return CreatedAtAction(
                    nameof(GetCompanyById),
                    new { companyId = created.CompanyId },
                    ApiResponse<CompanyDetailDto>.Ok(created, "Company created")
                );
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
        // GET /api/companie/{companyId}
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

       
        // PUT /api/companie/{companyId} — update company (Owner/HR)
        [HttpPut("{companyId:int}")]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status404NotFound)]
        [Authorize(Policy = "CompanyHRorOwner")]
        public async Task<ActionResult<ApiResponse<CompanyDetailDto>>> UpdateCompany(
            [FromRoute] int companyId,
            [FromBody] UpdateCompanyDto dto)
        {
            var actorUserId = User.GetUserId();

            try
            {
                var updated = await _companyService.UpdateCompanyAsync(companyId, dto, actorUserId);
                if (updated is null)
                    return NotFound(ApiResponse<CompanyDetailDto>.Fail("Company not found"));

                return Ok(ApiResponse<CompanyDetailDto>.Ok(updated, "Company updated"));
            }
            catch (ArgumentException ex)
            {
                // Validation errors (e.g., invalid SizeRange)
                return BadRequest(ApiResponse<CompanyDetailDto>.Fail(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                // Other logical errors you may choose to throw from service
                return BadRequest(ApiResponse<CompanyDetailDto>.Fail(ex.Message));
            }
            catch (UnauthorizedAccessException)
            {
                // Owner/HR only
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<CompanyDetailDto>.Fail("Forbidden"));
            }
        }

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

        // POST /api/companie/{companyId}/team — add member (Owner only)
        [HttpPost("{companyId:int}/team")]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [Authorize(Policy = "CompanyOwner")]
        public async Task<ActionResult<ApiResponse<object>>> AddCompanyMember(
            [FromRoute] int companyId, [FromBody] AddCompanyUserDto dto)
        {
            var actorUserId = User.GetUserId();
            try
            {
                var ok = await _companyService.AddCompanyUserAsync(companyId, dto, actorUserId);
                if (!ok)
                    return NotFound(ApiResponse<object>.Fail("Company not found"));

              
                return Ok(ApiResponse<object>.Ok(null!, "Member added"));

            }
            catch (ArgumentException ex)
            {
                return BadRequest(ApiResponse<object>.Fail(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.Fail(ex.Message));
            }
            catch (UnauthorizedAccessException)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<object>.Fail("Forbidden"));
            }
        }

        // DELETE /api/companie/{companyId}/team/{companyUserId} — remove member (Owner only)
        [HttpDelete("{companyId:int}/team/{companyUserId:int}")]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [Authorize(Policy = "CompanyOwner")]
        public async Task<ActionResult<ApiResponse<object>>> RemoveCompanyMember(
            [FromRoute] int companyId, [FromRoute] int companyUserId)
        {
            var actorUserId = User.GetUserId();
            try
            {
                var removed = await _companyService.RemoveCompanyUserAsync(companyId, companyUserId, actorUserId);
                if (!removed)
                    return NotFound(ApiResponse<object>.Fail("Team member not found"));

                // ✅ رجع 200 OK مع رسالة واضحة بدل 204 NoContent
                return Ok(ApiResponse<object>.Ok(null!, "Member removed"));
            }
            catch (UnauthorizedAccessException)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<object>.Fail("Forbidden"));
            }
        }


    }
}

