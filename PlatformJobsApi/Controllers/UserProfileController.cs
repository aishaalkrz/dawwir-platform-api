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
        private readonly IWebHostEnvironment _env;
        private readonly IProfileCompletenessService _completeness;

        public UserProfileController(IUserProfileService service, IWebHostEnvironment env, IProfileCompletenessService completeness)
        {
            _service = service;
            _env = env;
            _completeness = completeness;
        }

        // ===================== Helpers =====================
        private static string SanitizeFileName(string fileName)
        {
            var ext = Path.GetExtension(fileName);
            return $"{Guid.NewGuid():N}{ext}".ToLowerInvariant();
        }

        private (bool ok, string? relativePath, string? error) SaveUploadedFile(IFormFile file, string folderUnderWwwroot, string[] allowedExts)
        {
            try
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExts.Contains(ext))
                    return (false, null, "Invalid file extension.");

                // ensure wwwroot exists
                var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
                var targetFolder = Path.Combine(webRoot, folderUnderWwwroot.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(targetFolder);

                var safeName = SanitizeFileName(file.FileName);
                var fullPath = Path.Combine(targetFolder, safeName);

                using (var fs = new FileStream(fullPath, FileMode.Create))
                    file.CopyTo(fs);

                var relative = "/" + Path.Combine(folderUnderWwwroot, safeName).Replace('\\', '/');
                return (true, relative, null);
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        private void DeleteOldIfExists(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return;

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var fullPath = Path.Combine(webRoot, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(fullPath))
            {
                try { System.IO.File.Delete(fullPath); } catch { /* ignore */ }
            }
        }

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
            return Ok(ApiResponse<UserProfileDto>.Ok(profile));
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
        [HttpPut("{userId:int}/resume")]
        public async Task<IActionResult> UpdateResumeByPath(int userId, [FromBody] UpdateResumeDto dto)
        {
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

        [HttpPost("{userId:int}/skills")]
        public async Task<IActionResult> AddSkill(int userId, [FromBody] AddUserSkillDto dto)
        {
            var ok = await _service.AddSkillToUserAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to add skill."));
            return Ok(ApiResponse<string>.Ok("Skill added successfully."));
        }

        [HttpDelete("{userId:int}/skills/{skillId:int}")]
        public async Task<IActionResult> RemoveSkill(int userId, int skillId)
        {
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

        [HttpPost("{userId:int}/languages")]
        public async Task<IActionResult> AddLanguage(int userId, [FromBody] AddLanguageDto dto)
        {
            var ok = await _service.AddLanguageToUserAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to add language."));
            return Ok(ApiResponse<string>.Ok("Language added successfully."));
        }

        [HttpDelete("{userId:int}/languages/{language}")]
        public async Task<IActionResult> RemoveLanguage(int userId, string language)
        {
            var ok = await _service.RemoveLanguageFromUserAsync(userId, language);
            if (!ok) return NotFound(ApiResponse<string>.Fail("Language not found for user."));
            return Ok(ApiResponse<string>.Ok("Language removed successfully."));
        }

        // ===================== Uploads =====================
        // POST /api/profiles/{userId}/photo-upload
        [Authorize]
        [HttpPost("{userId:int}/photo-upload")]
        [RequestSizeLimit(10 * 1024 * 1024)] // 10MB
        public async Task<IActionResult> UploadPhoto(int userId, IFormFile? file)
        {
            if (file is null || file.Length == 0)
                return BadRequest(ApiResponse<string>.Fail("No file uploaded."));

            var allowedContent = new[] { "image/jpeg", "image/png", "image/webp", "image/jpg" };
            if (!allowedContent.Contains(file.ContentType))
                return BadRequest(ApiResponse<string>.Fail("Invalid image type."));

            var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var saved = SaveUploadedFile(file, "uploads/profiles", allowedExts);
            if (!saved.ok || string.IsNullOrWhiteSpace(saved.relativePath))
                return BadRequest(ApiResponse<string>.Fail(saved.error ?? "Failed to save file."));

            // حدث DB وأرجع المسار القديم لحذفه
            var (ok, oldPath) = await _service.UpdateProfilePhotoReturnOldAsync(userId, saved.relativePath);
            if (!ok)
            {
                // رجّع الملف لأن DB فشل (اختياري)
                DeleteOldIfExists(saved.relativePath);
                return BadRequest(ApiResponse<string>.Fail("Failed to update profile photo."));
            }

            // احذف القديم على الديسك (non-blocking)
            DeleteOldIfExists(oldPath);

            return Ok(ApiResponse<object>.Ok(new { url = saved.relativePath }));
        }

        // POST /api/profiles/{userId}/resume-upload
        [Authorize]
        [HttpPost("{userId:int}/resume-upload")]
        [RequestSizeLimit(20 * 1024 * 1024)] // 20MB
        public async Task<IActionResult> UploadResume(int userId, IFormFile? file)
        {
            if (file is null || file.Length == 0)
                return BadRequest(ApiResponse<string>.Fail("No file uploaded."));

            var allowedContent = new[]
            {
                "application/pdf",
                "application/msword",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
            };
            if (!allowedContent.Contains(file.ContentType))
                return BadRequest(ApiResponse<string>.Fail("Invalid resume type."));

            var allowedExts = new[] { ".pdf", ".doc", ".docx" };
            var saved = SaveUploadedFile(file, "uploads/resumes", allowedExts);
            if (!saved.ok || string.IsNullOrWhiteSpace(saved.relativePath))
                return BadRequest(ApiResponse<string>.Fail(saved.error ?? "Failed to save file."));

            var (ok, oldPath) = await _service.UpdateResumeReturnOldAsync(userId, saved.relativePath);
            if (!ok)
            {
                DeleteOldIfExists(saved.relativePath);
                return BadRequest(ApiResponse<string>.Fail("Failed to update resume."));
            }

            DeleteOldIfExists(oldPath);

            return Ok(ApiResponse<object>.Ok(new { url = saved.relativePath }));
        }
    }
}
