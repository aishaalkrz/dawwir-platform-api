using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class UserProfileService : IUserProfileService
    {
        private readonly IUserProfileRepository _repo;

        public UserProfileService(IUserProfileRepository repo)
        {
            _repo = repo;
        }

        // -------- Profile --------
        public async Task<UserProfileDto?> GetUserProfileAsync(int userId)
        {
            var user = await _repo.GetUserWithProfileAsync(userId);
            if (user == null) return null;

            var p = user.UserProfile;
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
                Skills = user.UserSkills
                    .Select(s => new UserSkillDto
                    {
                        SkillId = s.SkillId,
                        SkillName = s.Skill.SkillName,
                        Proficiency = s.Proficiency,
                        YearsExperience = s.YearsExperience
                    }).ToList(),
                Languages = user.UserLanguages.Select(l => l.Language).ToList()
            };
        }

        public async Task<bool> UpdateUserProfileAsync(int userId, UpdateUserProfileDto dto)
        {
            // Upsert
            var current = await _repo.GetProfileByUserIdAsync(userId);
            var profile = current ?? new UserProfile { UserId = userId, CreatedAt = DateTime.UtcNow, EmploymentStatus = "Not Set" };

            profile.Gender = dto.Gender ?? profile.Gender;
            profile.DateOfBirth = dto.DateOfBirth ?? profile.DateOfBirth; // DateOnly?
            profile.Bio = dto.Bio ?? profile.Bio;
            profile.LinkedinUrl = dto.LinkedInUrl ?? profile.LinkedinUrl;
            profile.GithubUrl = dto.GitHubUrl ?? profile.GithubUrl;
            profile.AddressCity = dto.AddressCity ?? profile.AddressCity;
            profile.AddressState = dto.AddressState ?? profile.AddressState;
            profile.AddressCountry = dto.AddressCountry ?? profile.AddressCountry;
            profile.EmploymentStatus = dto.EmploymentStatus ?? profile.EmploymentStatus;
            profile.EducationLevel = dto.EducationLevel ?? profile.EducationLevel;
            profile.EducationField = dto.EducationField ?? profile.EducationField;
            profile.SalaryMin = dto.SalaryMin ?? profile.SalaryMin;
            profile.UpdatedAt = DateTime.UtcNow;

            await _repo.UpsertProfileAsync(profile);
            return true;
        }

        public async Task<bool> UpdateResumeAsync(int userId, UpdateResumeDto dto)
        {
            await _repo.UpdateResumeAsync(userId, dto.ResumePath, DateTime.UtcNow);
            return true;
        }

        // -------- Skills --------
        public async Task<List<UserSkillDto>> GetUserSkillsAsync(int userId)
        {
            var skills = await _repo.GetUserSkillsAsync(userId);
            return skills.Select(s => new UserSkillDto
            {
                SkillId = s.SkillId,
                SkillName = s.Skill.SkillName,
                Proficiency = s.Proficiency,
                YearsExperience = s.YearsExperience
            }).ToList();
        }

        public async Task<bool> AddSkillToUserAsync(int userId, AddUserSkillDto dto)
        {
            var existing = await _repo.GetUserSkillAsync(userId, dto.SkillId);
            if (existing != null) return true; // أو عدّل القيم

            var us = new UserSkill
            {
                UserId = userId,
                SkillId = dto.SkillId,
                Proficiency = dto.Proficiency,
                YearsExperience = dto.YearsExperience
            };
            await _repo.AddUserSkillAsync(us);
            return true;
        }

        public async Task<bool> RemoveSkillFromUserAsync(int userId, int skillId)
        {
            var existing = await _repo.GetUserSkillAsync(userId, skillId);
            if (existing == null) return false;
            await _repo.RemoveUserSkillAsync(existing);
            return true;
        }

        // -------- Languages --------
        public async Task<List<string>> GetUserLanguagesAsync(int userId)
        {
            var langs = await _repo.GetUserLanguagesAsync(userId);
            return langs.Select(l => l.Language).ToList();
        }

        public async Task<bool> AddLanguageToUserAsync(int userId, AddLanguageDto dto)
        {
            var existing = await _repo.GetUserLanguageAsync(userId, dto.Language);
            if (existing != null) return true;

            await _repo.AddUserLanguageAsync(new UserLanguage
            {
                UserId = userId,
                Language = dto.Language
            });
            return true;
        }

        public async Task<bool> RemoveLanguageFromUserAsync(int userId, string language)
        {
            var existing = await _repo.GetUserLanguageAsync(userId, language);
            if (existing == null) return false;
            await _repo.RemoveUserLanguageAsync(existing);
            return true;
        }
    }
}
