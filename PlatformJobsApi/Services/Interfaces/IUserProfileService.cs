using PlatformJobsApi.DTOs.UserProfile;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IUserProfileService
    {
        Task<UserProfileDto?> GetUserProfileAsync(int userId);
        Task<bool> UpdateUserProfileAsync(int userId, UpdateUserProfileDto dto);
        Task<bool> UpdateResumeAsync(int userId, UpdateResumeDto dto);

        Task<List<UserSkillDto>> GetUserSkillsAsync(int userId);
        Task<bool> AddSkillToUserAsync(int userId, AddUserSkillDto dto);
        Task<bool> RemoveSkillFromUserAsync(int userId, int skillId);

        Task<List<string>> GetUserLanguagesAsync(int userId);
        Task<bool> AddLanguageToUserAsync(int userId, AddLanguageDto dto);
        Task<bool> RemoveLanguageFromUserAsync(int userId, string language);
    }
}
