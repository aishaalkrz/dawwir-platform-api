// Services/UserProfileService.cs
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Services
{
    public class UserProfileService : Interfaces.IUserProfileService
    {
        private readonly IUserProfileRepository _repo;

        public UserProfileService(IUserProfileRepository repo)
        {
            _repo = repo;
        }

        // ====================== READ ======================
        public async Task<UserProfileDto?> GetUserProfileAsync(int userId)
        {
            var user = await _repo.GetUserWithProfileAsync(userId);
            if (user is null) return null;

            var p = user.UserProfile; // قد يكون null إن لم يُنشأ بعد
            return new UserProfileDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,

                Gender = p?.Gender,
                DateOfBirth = p?.DateOfBirth,
                Bio = p?.Bio,
                LinkedInUrl = p?.LinkedinUrl,
                GitHubUrl = p?.GithubUrl,
                ProfilePhoto = p?.ProfilePhoto,

                AddressCity = p?.AddressCity,
                AddressState = p?.AddressState,
                AddressCountry = p?.AddressCountry,

                EmploymentStatus = p?.EmploymentStatus ?? "Not Set",
                EducationLevel = p?.EducationLevel,
                EducationField = p?.EducationField,

                ResumePath = p?.ResumePath,
                ResumeUploadedAt = p?.ResumeUploadedAt,

                SalaryMin = p?.SalaryMin,

                Skills = user.UserSkills.Select(us => new UserSkillDto
                {
                    SkillId = us.SkillId,
                    SkillName = us.Skill.SkillName,
                    Proficiency = us.Proficiency,
                    YearsExperience = us.YearsExperience
                }).ToList(),

                Languages = user.UserLanguages.Select(l => l.Language).ToList()
            };
        }

        // =================== UPDATE PROFILE ===================
        public async Task<bool> UpdateUserProfileAsync(int userId, UpdateUserProfileDto dto)
        {
            var profile = await _repo.GetProfileByUserIdAsync(userId) ?? new UserProfile { UserId = userId };

            profile.Gender = dto.Gender;
            profile.DateOfBirth = dto.DateOfBirth;
            profile.Bio = dto.Bio;
            profile.LinkedinUrl = dto.LinkedInUrl;
            profile.GithubUrl = dto.GitHubUrl;

            profile.AddressCity = dto.AddressCity;
            profile.AddressState = dto.AddressState;
            profile.AddressCountry = dto.AddressCountry;

            if (!string.IsNullOrWhiteSpace(dto.EmploymentStatus))
                profile.EmploymentStatus = dto.EmploymentStatus!;

            profile.EducationLevel = dto.EducationLevel;
            profile.EducationField = dto.EducationField;

            profile.SalaryMin = dto.SalaryMin;

            await _repo.UpsertProfileAsync(profile);
            return true;
        }

        // =================== RESUME (PATH ONLY) ===================
        public async Task<bool> UpdateResumeAsync(int userId, UpdateResumeDto dto)
        {
            // dto.ResumePath يجب أن يكون مسارًا نسبيًا صالحًا، ملفه مرفوع مسبقًا من الـController
            await _repo.UpdateResumeAsync(userId, dto.ResumePath, DateTime.UtcNow);
            return true;
        }

        // تُحدّث وتُرجع المسار القديم لحذفه من الـdisk خارج الخدمة
        public async Task<(bool ok, string? oldPath)> UpdateResumeReturnOldAsync(int userId, string newRelativePath)
        {
            var p = await _repo.GetProfileByUserIdAsync(userId);
            var old = p?.ResumePath;

            await _repo.UpdateResumeAsync(userId, newRelativePath, DateTime.UtcNow);
            return (true, old);
        }

        // =================== PROFILE PHOTO (PATH ONLY) ===================
        public async Task<bool> UpdateProfilePhotoAsync(int userId, string relativePath)
        {
            await _repo.UpdateProfilePhotoAsync(userId, relativePath);
            return true;
        }

        // تُحدّث وتُرجع المسار القديم لحذفه من الـdisk خارج الخدمة
        public async Task<(bool ok, string? oldPath)> UpdateProfilePhotoReturnOldAsync(int userId, string newRelativePath)
        {
            var p = await _repo.GetProfileByUserIdAsync(userId);
            var old = p?.ProfilePhoto;

            await _repo.UpdateProfilePhotoAsync(userId, newRelativePath);
            return (true, old);
        }

        // =================== SKILLS ===================
        public async Task<List<UserSkillDto>> GetUserSkillsAsync(int userId)
        {
            var list = await _repo.GetUserSkillsAsync(userId);
            return list.Select(us => new UserSkillDto
            {
                SkillId = us.SkillId,
                SkillName = us.Skill.SkillName,
                Proficiency = us.Proficiency,
                YearsExperience = us.YearsExperience
            }).ToList();
        }

        public async Task<bool> AddSkillToUserAsync(int userId, AddUserSkillDto dto)
        {
            // إن كنت قد أضفت الدالة المريحة في الريبوزيتوري:
            // return await _repo.AddOrUpdateSkillAsync(userId, dto.SkillId, dto.Proficiency, dto.YearsExperience);

            // بديل بدون الدالة المريحة:
            var existing = await _repo.GetUserSkillAsync(userId, dto.SkillId);
            if (existing is null)
            {
                var link = new UserSkill
                {
                    UserId = userId,
                    SkillId = dto.SkillId,
                    Proficiency = dto.Proficiency,
                    YearsExperience = dto.YearsExperience
                };
                await _repo.AddUserSkillAsync(link);
            }
            else
            {
                // نحدّث القيَم ثم نحفظ عبر الريبوزيتوري
                // ملاحظة: لأن الريبوزيتوري لا يملك Update صريح للـUserSkill،
                // يمكن تنفيذها بطريقتين:
                //   1) إضافة دالة UpdateUserSkillAsync في الريبوزيتوري (مُفضّل)
                //   2) Remove ثم Add (آمن مع مفتاح مركب UserId+SkillId)
                existing.Proficiency = dto.Proficiency;
                existing.YearsExperience = dto.YearsExperience;

                // خيار 2: إزالة ثم إضافة
                await _repo.RemoveUserSkillAsync(existing);
                await _repo.AddUserSkillAsync(existing);
            }
            return true;
        }

        public async Task<bool> RemoveSkillFromUserAsync(int userId, int skillId)
        {
            var existing = await _repo.GetUserSkillAsync(userId, skillId);
            if (existing is null) return false;

            await _repo.RemoveUserSkillAsync(existing);
            return true;
        }

        // =================== LANGUAGES ===================
        public async Task<List<string>> GetUserLanguagesAsync(int userId)
        {
            var list = await _repo.GetUserLanguagesAsync(userId);
            return list.Select(l => l.Language).ToList();
        }

        public async Task<bool> AddLanguageToUserAsync(int userId, AddLanguageDto dto)
        {
            var language = (dto.Language ?? "").Trim();
            if (language.Length == 0) return false;

            // إن كنت قد أضفت الدالة المريحة:
            // return await _repo.AddLanguageIdempotentAsync(userId, language);

            // بديل idempotent بدون الدالة المريحة:
            var exists = await _repo.GetUserLanguageAsync(userId, language);
            if (exists is null)
            {
                await _repo.AddUserLanguageAsync(new UserLanguage
                {
                    UserId = userId,
                    Language = language
                });
            }
            // إن وُجد بالفعل نعتبر العملية نجحت بدون إضافة تكرار
            return true;
        }

        public async Task<bool> RemoveLanguageFromUserAsync(int userId, string language)
        {
            language = (language ?? "").Trim();
            if (language.Length == 0) return false;

            var row = await _repo.GetUserLanguageAsync(userId, language);
            if (row is null) return false;

            await _repo.RemoveUserLanguageAsync(row);
            return true;
        }
    }
}
