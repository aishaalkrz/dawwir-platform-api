using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IUserProfileRepository
    {
        // الملف الشخصي + معلومات أساسية للمستخدم + Skills/Languages
        Task<User?> GetUserWithProfileAsync(int userId);

        // جلب الملف الشخصي فقط (إن وُجد)
        Task<UserProfile?> GetProfileByUserIdAsync(int userId);

        // إنشاء/تحديث الملف الشخصي (Upsert)
        Task<UserProfile> UpsertProfileAsync(UserProfile profile);

        // تحديث مسار السيرة الذاتية وختم الوقت
        Task UpdateResumeAsync(int userId, string resumePath, DateTime uploadedAtUtc);

        // === Skills ===
        Task<List<UserSkill>> GetUserSkillsAsync(int userId);
        Task<UserSkill?> GetUserSkillAsync(int userId, int skillId);
        Task AddUserSkillAsync(UserSkill userSkill);
        Task RemoveUserSkillAsync(UserSkill userSkill);

        // === Languages ===
        Task<List<UserLanguage>> GetUserLanguagesAsync(int userId);
        Task<UserLanguage?> GetUserLanguageAsync(int userId, string language);
        Task AddUserLanguageAsync(UserLanguage language);
        Task RemoveUserLanguageAsync(UserLanguage language);



        Task UpdateProfilePhotoAsync(int userId, string relativePath);               // صورة البروفايل
        Task<bool> AddOrUpdateSkillAsync(int userId, int skillId, int prof, int yrs); // اختياري: راحة
        Task<bool> AddLanguageIdempotentAsync(int userId, string language);
    }
}
