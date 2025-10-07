using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class UserProfileRepository : IUserProfileRepository
    {
        private readonly PlatformJobsContext _context;
        public UserProfileRepository(PlatformJobsContext context) => _context = context;

        public async Task<User?> GetUserWithProfileAsync(int userId)
        {
            return await _context.Users
                .Include(u => u.UserProfile)
                .Include(u => u.UserSkills).ThenInclude(us => us.Skill)
                .Include(u => u.UserLanguages)
                .FirstOrDefaultAsync(u => u.UserId == userId);
        }

        public async Task<UserProfile?> GetProfileByUserIdAsync(int userId)
        {
            return await _context.UserProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<UserProfile> UpsertProfileAsync(UserProfile profile)
        {
            var existing = await _context.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == profile.UserId);

            if (existing == null)
            {
                profile.CreatedAt = DateTime.UtcNow;
                _context.UserProfiles.Add(profile);
            }
            else
            {
                // حدّث الحقول المسموح بها فقط
                existing.Gender = profile.Gender;
                existing.DateOfBirth = profile.DateOfBirth;
                existing.Bio = profile.Bio;
                existing.LinkedinUrl = profile.LinkedinUrl;
                existing.GithubUrl = profile.GithubUrl;
                existing.ProfilePhoto = profile.ProfilePhoto;
                existing.AddressCity = profile.AddressCity;
                existing.AddressState = profile.AddressState;
                existing.AddressCountry = profile.AddressCountry;
                existing.EmploymentStatus = profile.EmploymentStatus;
                existing.EducationLevel = profile.EducationLevel;
                existing.EducationField = profile.EducationField;
                existing.SalaryMin = profile.SalaryMin;
                existing.UpdatedAt = DateTime.UtcNow;
                _context.UserProfiles.Update(existing);
            }

            await _context.SaveChangesAsync();
            return existing ?? profile;
        }

        public async Task UpdateResumeAsync(int userId, string resumePath, DateTime uploadedAtUtc)
        {
            var profile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
            {
                profile = new UserProfile
                {
                    UserId = userId,
                    ResumePath = resumePath,
                    ResumeUploadedAt = uploadedAtUtc,
                    CreatedAt = DateTime.UtcNow,
                    EmploymentStatus = "Not Set"
                };
                _context.UserProfiles.Add(profile);
            }
            else
            {
                profile.ResumePath = resumePath;
                profile.ResumeUploadedAt = uploadedAtUtc;
                profile.UpdatedAt = DateTime.UtcNow;
                _context.UserProfiles.Update(profile);
            }
            await _context.SaveChangesAsync();
        }

        // ===== Skills =====
        public async Task<List<UserSkill>> GetUserSkillsAsync(int userId)
        {
            return await _context.UserSkills
                .Include(us => us.Skill)
                .Where(us => us.UserId == userId)
                .ToListAsync();
        }

        public async Task<UserSkill?> GetUserSkillAsync(int userId, int skillId)
        {
            return await _context.UserSkills
                .Include(us => us.Skill)
                .FirstOrDefaultAsync(us => us.UserId == userId && us.SkillId == skillId);
        }

        public async Task AddUserSkillAsync(UserSkill userSkill)
        {
            _context.UserSkills.Add(userSkill);
            await _context.SaveChangesAsync();
        }

        public async Task RemoveUserSkillAsync(UserSkill userSkill)
        {
            _context.UserSkills.Remove(userSkill);
            await _context.SaveChangesAsync();
        }

        // ===== Languages =====
        public async Task<List<UserLanguage>> GetUserLanguagesAsync(int userId)
        {
            return await _context.UserLanguages
                .Where(ul => ul.UserId == userId)
                .ToListAsync();
        }

        public async Task<UserLanguage?> GetUserLanguageAsync(int userId, string language)
        {
            return await _context.UserLanguages
                .FirstOrDefaultAsync(ul => ul.UserId == userId && ul.Language == language);
        }

        public async Task AddUserLanguageAsync(UserLanguage language)
        {
            _context.UserLanguages.Add(language);
            await _context.SaveChangesAsync();
        }

        public async Task RemoveUserLanguageAsync(UserLanguage language)
        {
            _context.UserLanguages.Remove(language);
            await _context.SaveChangesAsync();
        }



        // ====== Profile Photo ======
        public async Task UpdateProfilePhotoAsync(int userId, string relativePath)
        {
            var profile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
            {
                profile = new UserProfile
                {
                    UserId = userId,
                    ProfilePhoto = relativePath,
                    CreatedAt = DateTime.UtcNow,
                    EmploymentStatus = "Not Set"
                };
                _context.UserProfiles.Add(profile);
            }
            else
            {
                profile.ProfilePhoto = relativePath;
                profile.UpdatedAt = DateTime.UtcNow;
                _context.UserProfiles.Update(profile);
            }
            await _context.SaveChangesAsync();
        }

        // ====== Convenience: AddOrUpdateSkill ======
        public async Task<bool> AddOrUpdateSkillAsync(int userId, int skillId, int proficiency, int yearsExperience)
        {
            // تأكد أن الـSkill موجود
            var skillExists = await _context.Skills.AnyAsync(s => s.SkillId == skillId);
            if (!skillExists) return false;

            var link = await _context.UserSkills
                .FirstOrDefaultAsync(us => us.UserId == userId && us.SkillId == skillId);

            if (link == null)
            {
                link = new UserSkill
                {
                    UserId = userId,
                    SkillId = skillId,
                    Proficiency = proficiency,
                    YearsExperience = yearsExperience
                };
                _context.UserSkills.Add(link);
            }
            else
            {
                link.Proficiency = proficiency;
                link.YearsExperience = yearsExperience;
                _context.UserSkills.Update(link);
            }
            await _context.SaveChangesAsync();
            return true;
        }

        // ====== Convenience: AddLanguage Idempotent ======
        public async Task<bool> AddLanguageIdempotentAsync(int userId, string language)
        {
            if (string.IsNullOrWhiteSpace(language)) return false;

            language = language.Trim();
            // لو تحب توحّد كيسينغ:
            // language = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(language.ToLowerInvariant());

            var exists = await _context.UserLanguages
                .AnyAsync(ul => ul.UserId == userId && ul.Language == language);

            if (!exists)
            {
                _context.UserLanguages.Add(new UserLanguage
                {
                    UserId = userId,
                    Language = language
                });
                await _context.SaveChangesAsync();
            }
            return true;
        }

    }
}
