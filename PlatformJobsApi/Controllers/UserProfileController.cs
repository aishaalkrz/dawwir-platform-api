using Microsoft.AspNetCore.RateLimiting;
using PlatformJobsApi.Services.Files;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/profiles")]
    public class UserProfileController : ControllerBase
    {
        private readonly IUserProfileService _service;
        private readonly ProfileFileStore _files;
        private readonly ProfileAccess _access;
        private readonly IProfileCompletenessService _completeness;

        public UserProfileController(IUserProfileService service, ProfileFileStore files, ProfileAccess access, IProfileCompletenessService completeness)
        {
            _service = service;
            _files = files;
            _access = access;
            _completeness = completeness;
        }

        private async Task<bool> OwnsTarget(int userId) =>
            GetCurrentUserId() == userId && await _access.IsActiveAsync(userId);

        private int? GetCurrentUserId()
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return int.TryParse(id, out var n) ? n : null;
        }

        [HttpGet("completeness")]
        public async Task<ActionResult<ProfileCompletenessDto>> GetCompleteness(CancellationToken ct)
        {
            var uid = GetCurrentUserId();
            if (uid is null) return Unauthorized(ApiResponse<string>.Fail("Unauthenticated."));

            var dto = await _completeness.GetForUserAsync(uid.Value, ct);
            return Ok(dto); // DTO خام كما يتوقع الفرونت
        }

        // ===================== ME =====================
        // GET /api/profiles/me
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile(CancellationToken ct)
        {
            var uid = GetCurrentUserId();
            if (uid is null) return Unauthorized(ApiResponse<string>.Fail("Unauthenticated."));

            var profile = await _service.GetUserProfileAsync(uid.Value);
            if (profile is null)
                return NotFound(ApiResponse<string>.Fail("User profile not found."));

            return Ok(ApiResponse<UserProfileDto>.Ok(profile));
        }

        // ===================== Profile (by id) =====================
        // GET /api/profiles/{userId}
        [HttpGet("{userId:int}")]
        public async Task<IActionResult> GetProfile(int userId)
        {
            var profile = await _service.GetUserProfileAsync(userId);
            if (profile is null)
                return NotFound(ApiResponse<string>.Fail("User profile not found."));
            var actor = GetCurrentUserId();
            if (actor.HasValue && await _access.CanReadPrivateProfileAsync(actor.Value, userId))
                return Ok(ApiResponse<UserProfileDto>.Ok(profile));
            return Ok(ApiResponse<PublicUserProfileDto>.Ok(new(profile.UserId, profile.FullName,
                profile.Bio, profile.ProfilePhoto, profile.Skills, profile.Languages)));
        }
        // PUT /api/profiles/me
        [Authorize]
        [HttpPut("me")]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateUserProfileDto dto)
        {
            var uid = GetCurrentUserId();
            if (uid is null)
                return Unauthorized(ApiResponse<string>.Fail("Unauthenticated."));

            var ok = await _service.UpdateUserProfileAsync(uid.Value, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to update profile."));
            return Ok(ApiResponse<string>.Ok("Profile updated successfully."));
        }


        // ===================== Resume (by path DTO) =====================
        // ملاحظة: هذا يصلح عندما يكون لديك مسار جاهز (بدون رفع ملف هنا)
        // PUT /api/profiles/{userId}/resume
        [Authorize]
        [HttpPut("{userId:int}/resume")]
        public async Task<IActionResult> UpdateResumeByPath(int userId, [FromBody] UpdateResumeDto dto)
        {
            if (!await OwnsTarget(userId)) return Forbid();
            if (!_files.Owns(userId, dto.ResumePath) || !_files.Exists(userId, dto.ResumePath))
                return BadRequest(ApiResponse<string>.Fail("Invalid or unowned resume identifier. Upload a new resume first."));
            var ok = await _service.UpdateResumeAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to update resume."));
            return Ok(ApiResponse<string>.Ok("Resume updated successfully."));
        }

        // ===================== Skills =====================
        [HttpGet("{userId:int}/skills")]
        public async Task<IActionResult> GetSkills(int userId)
        {
            var skills = await _service.GetUserSkillsAsync(userId);
            return Ok(ApiResponse<List<UserSkillDto>>.Ok(skills));
        }

        [Authorize]
        [HttpPost("{userId:int}/skills")]
        public async Task<IActionResult> AddSkill(int userId, [FromBody] AddUserSkillDto dto)
        {
            if (!await OwnsTarget(userId)) return Forbid();
            var ok = await _service.AddSkillToUserAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to add skill."));
            return Ok(ApiResponse<string>.Ok("Skill added successfully."));
        }

        [Authorize]
        [HttpDelete("{userId:int}/skills/{skillId:int}")]
        public async Task<IActionResult> RemoveSkill(int userId, int skillId)
        {
            if (!await OwnsTarget(userId)) return Forbid();
            var ok = await _service.RemoveSkillFromUserAsync(userId, skillId);
            if (!ok) return NotFound(ApiResponse<string>.Fail("Skill not found for user."));
            return Ok(ApiResponse<string>.Ok("Skill removed successfully."));
        }

        // ===================== Languages =====================
        [HttpGet("{userId:int}/languages")]
        public async Task<IActionResult> GetLanguages(int userId)
        {
            var langs = await _service.GetUserLanguagesAsync(userId);
            return Ok(ApiResponse<List<string>>.Ok(langs));
        }

        [Authorize]
        [HttpPost("{userId:int}/languages")]
        public async Task<IActionResult> AddLanguage(int userId, [FromBody] AddLanguageDto dto)
        {
            if (!await OwnsTarget(userId)) return Forbid();
            var ok = await _service.AddLanguageToUserAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to add language."));
            return Ok(ApiResponse<string>.Ok("Language added successfully."));
        }

        [Authorize]
        [HttpDelete("{userId:int}/languages/{language}")]
        public async Task<IActionResult> RemoveLanguage(int userId, string language)
        {
            if (!await OwnsTarget(userId)) return Forbid();
            var ok = await _service.RemoveLanguageFromUserAsync(userId, language);
            if (!ok) return NotFound(ApiResponse<string>.Fail("Language not found for user."));
            return Ok(ApiResponse<string>.Ok("Language removed successfully."));
        }

        // ===================== Uploads =====================
        // POST /api/profiles/{userId}/photo-upload
        [Authorize]
        [EnableRateLimiting("upload")]
        [HttpPost("{userId:int}/photo-upload")]
        [RequestSizeLimit(11 * 1024 * 1024)] // 10MB file plus multipart overhead
        public async Task<IActionResult> UploadPhoto(int userId, IFormFile? file)
        {
            if (!await OwnsTarget(userId)) return Forbid();
            if (file is null || file.Length == 0)
                return BadRequest(ApiResponse<string>.Fail("No file uploaded."));

            try
            {
                var reference = await _files.SavePhotoAsync(userId, file);
                await _service.UpdateProfilePhotoAsync(userId, reference);
                return Ok(ApiResponse<object>.Ok(new { url = reference }));
            }
            catch (ArgumentException ex) { return BadRequest(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext))); }
        }

        // POST /api/profiles/{userId}/resume-upload
        [Authorize]
        [EnableRateLimiting("upload")]
        [HttpPost("{userId:int}/resume-upload")]
        [RequestSizeLimit(21 * 1024 * 1024)] // 20MB file plus multipart overhead
        public async Task<IActionResult> UploadResume(int userId, IFormFile? file)
        {
            if (!await OwnsTarget(userId)) return Forbid();
            if (file is null || file.Length == 0)
                return BadRequest(ApiResponse<string>.Fail("No file uploaded."));

            try
            {
                var reference = await _files.SaveResumeAsync(userId, file);
                await _service.UpdateResumeAsync(userId, new UpdateResumeDto { ResumePath = reference });
                return Ok(ApiResponse<object>.Ok(new { url = reference }));
            }
            catch (ArgumentException ex) { return BadRequest(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext))); }
        }
    }
}
