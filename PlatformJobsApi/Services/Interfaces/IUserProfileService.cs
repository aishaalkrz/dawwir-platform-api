// Services/Interfaces/IUserProfileService.cs
using PlatformJobsApi.DTOs.UserProfile;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IUserProfileService
    {
        Task<UserProfileDto?> GetUserProfileAsync(int userId);

        Task<bool> UpdateUserProfileAsync(int userId, UpdateUserProfileDto dto);

        Task<bool> UpdateResumeAsync(int userId, UpdateResumeDto dto);

        // Skills
        Task<List<UserSkillDto>> GetUserSkillsAsync(int userId);
        Task<bool> AddSkillToUserAsync(int userId, AddUserSkillDto dto);
        Task<bool> RemoveSkillFromUserAsync(int userId, int skillId);

        // Languages
        Task<List<string>> GetUserLanguagesAsync(int userId);
        Task<bool> AddLanguageToUserAsync(int userId, AddLanguageDto dto);
        Task<bool> RemoveLanguageFromUserAsync(int userId, string language);

        Task<bool> UpdateProfilePhotoAsync(int userId, string relativePath);


        Task<(bool ok, string? oldPath)> UpdateProfilePhotoReturnOldAsync(int userId, string newRelativePath);

        Task<(bool ok, string? oldPath)> UpdateResumeReturnOldAsync(int userId, string newRelativePath);
    }
}
