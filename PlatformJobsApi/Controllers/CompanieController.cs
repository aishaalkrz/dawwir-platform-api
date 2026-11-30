using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.DTOs.Review;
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
            catch (ArgumentException ex) { return BadRequest(ApiResponse<CompanyDetailDto>.Fail(SafeErrors.Message(ex, HttpContext))); }
            catch (InvalidOperationException ex) { return BadRequest(ApiResponse<CompanyDetailDto>.Fail(SafeErrors.Message(ex, HttpContext))); }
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
            catch (ArgumentException ex) { return BadRequest(SafeErrors.Message(ex, HttpContext)); }
            catch (InvalidOperationException ex) { return BadRequest(SafeErrors.Message(ex, HttpContext)); }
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
            catch (ArgumentException ex) { return BadRequest(SafeErrors.Message(ex, HttpContext)); }
            catch (InvalidOperationException ex) { return BadRequest(SafeErrors.Message(ex, HttpContext)); }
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
        [EnableRateLimiting("upload")]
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
            catch (ArgumentException ex) { return BadRequest(ApiResponse<CompanyDetailDto>.Fail(SafeErrors.Message(ex, HttpContext))); }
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
    

    [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(CompanyListResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<CompanyListResponse>> GetAllCompanies(
    [FromQuery] CompanySearchParams searchParams)
        {
            try
            {
                var result = await _companyService.GetCompaniesAsync(searchParams);
                return Ok(result);
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { message = "حدث خطأ في الخادم" });
            }
        }

        /// <summary>
        /// الحصول على تفاصيل شركة كاملة مع التقييمات والوظائف (عامة)
        /// GET: api/companie/{companyId}/details
        /// </summary>
        // Controller
        [HttpGet("{companyId:int}/details")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<CompanyDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<CompanyDetailDto>>> GetCompanyFullDetails(int companyId)
        {
            var dto = await _companyService.GetCompanyFullDetailsAsync(companyId);
            if (dto == null)
                return NotFound(ApiResponse<CompanyDetailDto>.Fail("الشركة غير موجودة"));

            return Ok(ApiResponse<CompanyDetailDto>.Ok(dto));
        }


        /// <summary>
        /// الحصول على وظائف الشركة النشطة (عامة)
        /// GET: api/companie/{companyId}/jobs
        /// </summary>
        [HttpGet("{companyId:int}/jobs")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<List<CompanyJobDto>>), StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<List<CompanyJobDto>>>> GetCompanyActiveJobs(int companyId)
        {
            try
            {
                var jobs = await _companyService.GetCompanyActiveJobsAsync(companyId);
                return Ok(ApiResponse<List<CompanyJobDto>>.Ok(jobs));
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    ApiResponse<List<CompanyJobDto>>.Fail("حدث خطأ في الخادم"));
            }
        }

        /// <summary>
        /// الحصول على إحصائيات تقييمات الشركة (عامة)
        /// GET: api/companie/{companyId}/ratings/stats
        /// </summary>
        [HttpGet("{companyId:int}/ratings/stats")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<CompanyRatingStatsDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<CompanyRatingStatsDto>>> GetCompanyRatingStats(int companyId)
        {
            try
            {
                var stats = await _companyService.GetCompanyRatingStatsAsync(companyId);
                return Ok(ApiResponse<CompanyRatingStatsDto>.Ok(stats));
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    ApiResponse<CompanyRatingStatsDto>.Fail("حدث خطأ في الخادم"));
            }
        }

        /// <summary>
        /// الحصول على مراجعات الشركة (عامة)
        /// GET: api/companie/{companyId}/reviews
        /// </summary>
        [HttpGet("{companyId:int}/reviews")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<List<CompanyReviewDto>>), StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<List<CompanyReviewDto>>>> GetCompanyReviews(
            int companyId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                var reviews = await _companyService.GetCompanyReviewsAsync(companyId, pageNumber, pageSize);
                return Ok(ApiResponse<List<CompanyReviewDto>>.Ok(reviews));
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    ApiResponse<List<CompanyReviewDto>>.Fail("حدث خطأ في الخادم"));
            }
        }

        /// <summary>
        /// إضافة تقييم لشركة (يتطلب تسجيل دخول)
        /// POST: api/companie/{companyId}/reviews
        /// </summary>
        [HttpPost("{companyId:int}/reviews")]
        [Authorize] // بدون Policy - فقط تسجيل دخول
        [ProducesResponseType(typeof(ApiResponse<CompanyReviewDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<ApiResponse<CompanyReviewDto>>> AddReview(
            int companyId,
            [FromBody] CreateReviewDto reviewDto)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                    return Unauthorized(ApiResponse<CompanyReviewDto>.Fail("غير مصرح"));

                reviewDto.CompanyId = companyId;

                var result = await _companyService.AddReviewAsync(userId.Value, reviewDto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ApiResponse<CompanyReviewDto>
                    {
                        Success = false,
                        Message = "حدث خطأ في الخادم"
                    });
            }
        }

        /// <summary>
        /// تحديث تقييم موجود (يتطلب تسجيل دخول)
        /// PUT: api/companie/reviews/{reviewId}
        /// </summary>
        [HttpPut("reviews/{reviewId:int}")]
        [Authorize] // بدون Policy - فقط تسجيل دخول
        [ProducesResponseType(typeof(ApiResponse<CompanyReviewDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<ApiResponse<CompanyReviewDto>>> UpdateReview(
            int reviewId,
            [FromBody] UpdateReviewDto reviewDto)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                    return Unauthorized(ApiResponse<CompanyReviewDto>.Fail("غير مصرح"));

                reviewDto.ReviewId = reviewId;

                var result = await _companyService.UpdateReviewAsync(userId.Value, reviewDto);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ApiResponse<CompanyReviewDto>
                    {
                        Success = false,
                        Message = "حدث خطأ في الخادم"
                    });
            }
        }

        /// <summary>
        /// حذف تقييم (يتطلب تسجيل دخول)
        /// DELETE: api/companie/reviews/{reviewId}
        /// </summary>
        [HttpDelete("reviews/{reviewId:int}")]
        [Authorize] // بدون Policy - فقط تسجيل دخول
        [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteReview(int reviewId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                    return Unauthorized(ApiResponse<bool>.Fail("غير مصرح"));

                var result = await _companyService.DeleteReviewAsync(userId.Value, reviewId);

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "حدث خطأ في الخادم"
                    });
            }
        }

        /// <summary>
        /// التحقق من وجود تقييم للمستخدم على الشركة
        /// GET: api/companie/{companyId}/reviews/my-review
        /// </summary>
        [HttpGet("{companyId:int}/reviews/my-review")]
        [Authorize] // بدون Policy - فقط تسجيل دخول
        [ProducesResponseType(typeof(ApiResponse<CompanyReviewDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<CompanyReviewDto>>> GetMyReview(int companyId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null)
                    return Unauthorized(ApiResponse<CompanyReviewDto>.Fail("غير مصرح"));

                var review = await _companyService.GetUserReviewForCompanyAsync(userId.Value, companyId);

                if (review == null)
                    return NotFound(ApiResponse<CompanyReviewDto>.Fail("لا يوجد تقييم"));

                return Ok(ApiResponse<CompanyReviewDto>.Ok(review));
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    ApiResponse<CompanyReviewDto>.Fail("حدث خطأ في الخادم"));
            }
        }

        /// <summary>
        /// الحصول على متوسط تقييم الشركة (عامة)
        /// GET: api/companie/{companyId}/ratings/average
        /// </summary>
        [HttpGet("{companyId:int}/ratings/average")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<decimal>), StatusCodes.Status200OK)]
        public async Task<ActionResult<ApiResponse<decimal>>> GetCompanyAverageRating(int companyId)
        {
            try
            {
                var average = await _companyService.GetCompanyAverageRatingAsync(companyId);
                return Ok(ApiResponse<decimal>.Ok(average));
            }
            catch (Exception ex)
            {
                SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
                return StatusCode(StatusCodes.Status500InternalServerError,
                    ApiResponse<decimal>.Fail("حدث خطأ في الخادم"));
            }
        }
    }
    }

