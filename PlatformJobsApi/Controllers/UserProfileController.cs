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

        public UserProfileController(IUserProfileService service)
        {
            _service = service;
        }

        // PROFILE-01: Get User Profile
        // GET /api/profiles/{userId}
        [HttpGet("{userId:int}")]
        public async Task<IActionResult> GetProfile(int userId)
        {
            var profile = await _service.GetUserProfileAsync(userId);
            if (profile is null)
                return NotFound(ApiResponse<string>.Fail("User profile not found."));
            return Ok(ApiResponse<UserProfileDto>.Ok(profile));
        }

        // PROFILE-02: Update Profile Info
        // PUT /api/profiles/{userId}
        [HttpPut("{userId:int}")]
        public async Task<IActionResult> UpdateProfile(int userId, [FromBody] UpdateUserProfileDto dto)
        {
            var ok = await _service.UpdateUserProfileAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to update profile."));
            return Ok(ApiResponse<string>.Ok("Profile updated successfully."));
        }

        // PROFILE-03: Upload/Update Resume
        // PUT /api/profiles/{userId}/resume
        [HttpPut("{userId:int}/resume")]
        public async Task<IActionResult> UpdateResume(int userId, [FromBody] UpdateResumeDto dto)
        {
            var ok = await _service.UpdateResumeAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to update resume."));
            return Ok(ApiResponse<string>.Ok("Resume updated successfully."));
        }

        // PROFILE-04: Get User Skills (اختياري مفيد للـ UI)
        // GET /api/profiles/{userId}/skills
        [HttpGet("{userId:int}/skills")]
        public async Task<IActionResult> GetSkills(int userId)
        {
            var skills = await _service.GetUserSkillsAsync(userId);
            return Ok(ApiResponse<List<UserSkillDto>>.Ok(skills));
        }

        // PROFILE-04: Add Skill
        // POST /api/profiles/{userId}/skills
        [HttpPost("{userId:int}/skills")]
        public async Task<IActionResult> AddSkill(int userId, [FromBody] AddUserSkillDto dto)
        {
            var ok = await _service.AddSkillToUserAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to add skill."));
            return Ok(ApiResponse<string>.Ok("Skill added successfully."));
        }

        // PROFILE-04: Remove Skill
        // DELETE /api/profiles/{userId}/skills/{skillId}
        [HttpDelete("{userId:int}/skills/{skillId:int}")]
        public async Task<IActionResult> RemoveSkill(int userId, int skillId)
        {
            var ok = await _service.RemoveSkillFromUserAsync(userId, skillId);
            if (!ok) return NotFound(ApiResponse<string>.Fail("Skill not found for user."));
            return Ok(ApiResponse<string>.Ok("Skill removed successfully."));
        }

        // PROFILE-05: Get Languages (اختياري مفيد للـ UI)
        // GET /api/profiles/{userId}/languages
        [HttpGet("{userId:int}/languages")]
        public async Task<IActionResult> GetLanguages(int userId)
        {
            var langs = await _service.GetUserLanguagesAsync(userId);
            return Ok(ApiResponse<List<string>>.Ok(langs));
        }

        // PROFILE-05: Add Language
        // POST /api/profiles/{userId}/languages
        [HttpPost("{userId:int}/languages")]
        public async Task<IActionResult> AddLanguage(int userId, [FromBody] AddLanguageDto dto)
        {
            var ok = await _service.AddLanguageToUserAsync(userId, dto);
            if (!ok) return BadRequest(ApiResponse<string>.Fail("Failed to add language."));
            return Ok(ApiResponse<string>.Ok("Language added successfully."));
        }

        // PROFILE-05: Remove Language
        // DELETE /api/profiles/{userId}/languages/{language}
        [HttpDelete("{userId:int}/languages/{language}")]
        public async Task<IActionResult> RemoveLanguage(int userId, string language)
        {
            var ok = await _service.RemoveLanguageFromUserAsync(userId, language);
            if (!ok) return NotFound(ApiResponse<string>.Fail("Language not found for user."));
            return Ok(ApiResponse<string>.Ok("Language removed successfully."));
        }
    }
}
