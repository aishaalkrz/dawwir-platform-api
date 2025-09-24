using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Jobs;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class JobService : IJobService
    {
        private readonly IJobRepository _jobRepository;
        private readonly ICompanyUserRepository _companyUserRepository;
        private readonly IUserRoleRepository _userRoleRepository;

        private static readonly string[] CompanyAllowedRoles = new[] { "Owner", "HR" };

        public JobService(
             IJobRepository jobRepository,
             ICompanyUserRepository companyUserRepository,
             IUserRoleRepository userRoleRepository)
        {
            _jobRepository = jobRepository;
            _companyUserRepository = companyUserRepository;
            _userRoleRepository = userRoleRepository;
        }

        private async Task<bool> CanManageJobsAsync(int userId, int companyId)
        {
            var systemRoles = await _userRoleRepository.GetSystemRolesForUserAsync(userId);
            if (systemRoles.Any(r =>
                    r.RoleScope.Equals("system", StringComparison.OrdinalIgnoreCase) &&
                    r.RoleName.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            var companyRoles = await _companyUserRepository.GetCompanyRolesForUserAsync(userId);
            return companyRoles.Any(r =>
                r.CompanyId == companyId &&
                CompanyAllowedRoles.Contains(r.RoleName, StringComparer.OrdinalIgnoreCase));
        }

        public async Task<JobDetailDto> CreateJobAsync(int ownerUserId, int companyId, CreateJobRequestDto dto)
        {
            if (!await CanManageJobsAsync(ownerUserId, companyId))
                throw new UnauthorizedAccessException("Not allowed to create jobs for this company.");

            var job = new Job
            {
                CompanyId = companyId,
                Title = dto.Title,
                SalaryMin = dto.SalaryMin,
                SalaryMax = dto.SalaryMax,
                JobDeadline = dto.JobDeadline,
                LanguagesRequired = dto.LanguagesRequired,
                LocationCity = dto.LocationCity,
                LocationState = dto.LocationState,
                LocationCountry = dto.LocationCountry,
                IsRemote = dto.IsRemote,
                ExperienceLevel = dto.ExperienceLevel,
                Benefits = dto.Benefits,
                Description = dto.Description,
                JobType = dto.JobType,
                JobStatus = dto.JobStatus,
                EducationLevel = dto.EducationLevel
            };

            job = await _jobRepository.AddJobAsync(job);

            // ربط الكاتيجوري والمهارات لو أُرسلت IDs
            var categoryIds = (dto.CategoryId ?? new List<int>()).Distinct().ToList();
            var skillIds = (dto.Skills ?? new List<JobSkillInputDto>())
                      .Select(s => s.SkillId)
                      .Distinct()
                      .ToList();

            if (categoryIds.Count > 0) await _jobRepository.SetJobCategoriesAsync(job.JobId, categoryIds);

            // skills (بالكامل)
            if (dto.Skills?.Any() == true) await _jobRepository.SetJobSkillsAsync(job.JobId, dto.Skills!);

            // إعادة تحميل الوظيفة مع الـ includes للحصول على الأسماء
            job = await _jobRepository.GetJobByIdAsync(
                job.JobId,
                includeCompany: true,
                includeCategories: true,
                includeSkills: true
            ) ?? job;

            return new JobDetailDto
            {
                JobId = job.JobId,
                Title = job.Title,
                CompanyName = job.Company?.CompanyName ?? string.Empty,
                LocationCity = job.LocationCity,
                LocationState = job.LocationState,
                LocationCountry = job.LocationCountry,
                LanguagesRequired = job.LanguagesRequired,
                IsRemote = job.IsRemote,
                JobType = job.JobType,
                JobDeadline = job.JobDeadline,
                ExperienceLevel = job.ExperienceLevel,
                EducationLevel = job.EducationLevel,
                JobStatus = job.JobStatus,
                PostedAt = job.PostedAt,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                Description = job.Description,
                Benefits = job.Benefits,



                // ⬇️ أسماء واضحة
                Categories = job.Categories?.Select(c => c.CategoryName).ToList() ?? new List<string>(),
                Skills = job.JobSkills?
                .Select(js => js.Skill != null ? js.Skill.SkillName : null)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
                ?? new List<string>(),




            };
        }
        public async Task<PagedResult<JobSummaryDto>> GetCompanyJobsAsync(int companyId, JobQuery q)
        {
            await _jobRepository.ExpireJobsAsync(DateTime.Now);
            return await _jobRepository.GetCompanyJobsPageAsync(companyId, q);
        }

        public async Task<JobDetailDto?> GetJobByIdAsync(int jobId)
        {
            var job = await _jobRepository.GetJobByIdAsync(
                jobId,
                includeCompany: true,
                includeCategories: true,
                includeSkills: true
            );
            if (job == null) return null;

            // حارس انتهاء الصلاحية
            var now = DateTime.Now;
            if (job.JobDeadline.HasValue &&
                job.JobDeadline.Value < now &&
                (job.JobStatus == "Open" || job.JobStatus == "Paused"))
            {
                job.JobStatus = "Cancelled";
                await _jobRepository.UpdateJobAsync(job);   // نحفظه فعليًا
            }

            return new JobDetailDto
            {
                JobId = job.JobId,
                Title = job.Title,
                CompanyName = job.Company?.CompanyName ?? string.Empty,
                LocationCity = job.LocationCity,
                LocationState = job.LocationState,
                LocationCountry = job.LocationCountry,
                LanguagesRequired = job.LanguagesRequired,
                IsRemote = job.IsRemote,
                JobType = job.JobType,
                ExperienceLevel = job.ExperienceLevel,
                EducationLevel = job.EducationLevel,
                JobStatus = job.JobStatus,      // ستكون Cancelled إن انتهت
                PostedAt = job.PostedAt,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                Description = job.Description,
                Benefits = job.Benefits,
                Categories = job.Categories?.Select(c => c.CategoryName).ToList() ?? new(),
                Skills = job.JobSkills?
                    .Select(js => js.Skill != null ? js.Skill.SkillName : null)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList() ?? new(),
                JobDeadline = job.JobDeadline   // تأكد أنها موجودة في DTO
            };
        }


        public async Task<bool> UpdateJobAsync(int jobId, int ownerUserId, UpdateJobRequestDto dto)
        {
            var job = await _jobRepository.GetJobByIdAsync(jobId);
            if (job == null) return false;

            if (!await CanManageJobsAsync(ownerUserId, job.CompanyId))
                throw new UnauthorizedAccessException("Not allowed to update jobs for this company.");

            job.Title = dto.Title;
            job.SalaryMin = dto.SalaryMin;
            job.SalaryMax = dto.SalaryMax;
            job.JobDeadline = dto.JobDeadline;
            job.LanguagesRequired = dto.LanguagesRequired;
            job.LocationCity = dto.LocationCity;
            job.LocationState = dto.LocationState;
            job.LocationCountry = dto.LocationCountry;
            job.IsRemote = dto.IsRemote;
            job.ExperienceLevel = dto.ExperienceLevel;
            job.Benefits = dto.Benefits;
            job.Description = dto.Description;
            job.JobType = dto.JobType;
            job.JobStatus = dto.JobStatus;
            job.EducationLevel = dto.EducationLevel;
            await _jobRepository.UpdateJobAsync(job);

            // (اختياري) لو أضفت لاحقاً Update يتضمن CategoryIds/SkillIds
            // await _jobRepository.SetJobCategoriesAsync(job.JobId, dto.CategoryIds ?? new List<int>());
            // await _jobRepository.SetJobSkillsAsync(job.JobId, dto.SkillIds ?? new List<int>());

            return true;
        }

        public async Task<bool> DeleteJobAsync(int jobId, int ownerUserId)
        {
            var job = await _jobRepository.GetJobByIdAsync(jobId);
            if (job == null) return false;

            if (!await CanManageJobsAsync(ownerUserId, job.CompanyId))
                throw new UnauthorizedAccessException("Not allowed to delete jobs for this company.");

            await _jobRepository.DeleteJobAsync(job);
            return true;
        }

        public async Task<bool> UpdateJobStatusAsync(int jobId, int ownerUserId, UpdateJobStatusDto dto)
        {
            var job = await _jobRepository.GetJobByIdAsync(jobId);
            if (job == null) return false;

            if (!await CanManageJobsAsync(ownerUserId, job.CompanyId))
                throw new UnauthorizedAccessException("Not allowed to change job status for this company.");

            job.JobStatus = dto.JobStatus;
            await _jobRepository.UpdateJobAsync(job);
            return true;
        }

        public async Task<List<JobSummaryDto>> SearchJobsAsync(JobSearchDto filter)
        {
            var jobs = await _jobRepository.SearchJobsAsync(filter);
            return jobs.Select(job => new JobSummaryDto
            {
                JobId = job.JobId,
                Title = job.Title,
                CompanyName = job.Company?.CompanyName ?? "",
                LocationCity = job.LocationCity,
                JobType = job.JobType,
                ExperienceLevel = job.ExperienceLevel,
                JobStatus = job.JobStatus,
                PostedAt = job.PostedAt,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                IsRemote = job.IsRemote
            }).ToList();
        }
        public async Task<List<JobSummaryDto>> GetLatestJobsAsync(int count)
        {

            await _jobRepository.ExpireJobsAsync(DateTime.Now);
            var jobs = await _jobRepository.GetLatestJobsAsync(count);
            return jobs.Select(job => new JobSummaryDto
            {
                JobId = job.JobId,
                Title = job.Title,
                CompanyName = job.Company?.CompanyName ?? "",
                LocationCity = job.LocationCity,
                JobType = job.JobType,
                ExperienceLevel = job.ExperienceLevel,
                JobStatus = job.JobStatus,
                PostedAt = job.PostedAt,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                IsRemote = job.IsRemote
            }).ToList();
        }

    }
}
