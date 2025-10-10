using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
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
        private readonly PlatformJobsContext _ctx;

        private static readonly string[] CompanyAllowedRoles = new[] { "Owner", "HR" };

        public JobService(
            IJobRepository jobRepository,
            ICompanyUserRepository companyUserRepository,
            IUserRoleRepository userRoleRepository,
            PlatformJobsContext ctx)
        {
            _jobRepository = jobRepository;
            _companyUserRepository = companyUserRepository;
            _userRoleRepository = userRoleRepository;
            _ctx = ctx; // ✅ إصلاح
        }

        // ==== Auth ====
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

        // ==== Create ====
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
                JobDeadline = dto.JobDeadline,          // يفترض أنها DateTime? في الـ DTO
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

            using (var tx = await _ctx.Database.BeginTransactionAsync())
            {
                job = await _jobRepository.AddJobAsync(job);

                var categoryIds = (dto.CategoryId ?? new List<int>()).Distinct().ToList();
                if (categoryIds.Count > 0)
                    await _jobRepository.SetJobCategoriesAsync(job.JobId, categoryIds);

                if (dto.Skills?.Any() == true)
                    await _jobRepository.SetJobSkillsAsync(job.JobId, dto.Skills!);

                await tx.CommitAsync();
            }

            var loaded = await _jobRepository.GetJobByIdAsync(job.JobId, includeCompany: true, includeCategories: true, includeSkills: true)
                         ?? job;

            return MapToDetail(loaded);
        }

        // ==== Read (paged) ====
        public async Task<PagedResult<JobSummaryDto>> GetCompanyJobsAsync(int companyId, JobQuery q)
        {
            await _jobRepository.ExpireJobsAsync(DateTime.Now);
            return await _jobRepository.GetCompanyJobsPageAsync(companyId, q);
        }

        // قبل:
        // public async Task<JobDetailDto?> GetJobByIdAsync(int jobId)

        // بعد:
        public async Task<JobDetailDto?> GetJobByIdAsync(int jobId, int? viewerUserId = null)
        {
            var job = await _jobRepository.GetJobByIdAsync(
                jobId, includeCompany: true, includeCategories: true, includeSkills: true);
            if (job == null) return null;

            // حارس انتهاء الصلاحية (يفضّل UTC لو قاعدة بياناتك UTC)
            var now = DateTime.UtcNow;
            if (job.JobDeadline.HasValue &&
                job.JobDeadline.Value < now &&
                (job.JobStatus == "Open" || job.JobStatus == "Paused"))
            {
                job.JobStatus = "Cancelled";
                await _jobRepository.UpdateJobAsync(job);
            }

            var dto = MapToDetail(job);

            // ✅ حساب فلاغ الملكية
            if (viewerUserId.HasValue)
                dto.IsOwnerOfCompany = await IsOwnerOfCompanyAsync(viewerUserId.Value, job.CompanyId);
            else
                dto.IsOwnerOfCompany = false;

            return dto;
        }

        // ==== Update (basic fields + relations) ====
        public async Task<bool> UpdateJobAsync(int jobId, int ownerUserId, UpdateJobRequestDto dto)
        {
            if (jobId != dto.JobId) throw new ArgumentException("Mismatched job ID.");

            var job = await _jobRepository.GetJobByIdAsync(jobId, includeCompany: true, includeCategories: false, includeSkills: false);
            if (job == null) return false;

            // ✅ تفعيل الصلاحيات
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

            using (var tx = await _ctx.Database.BeginTransactionAsync())
            {
                await _jobRepository.UpdateJobAsync(job);

                // استبدال العلاقات إن أُرسلت
                if (dto.CategoryId != null)
                    await _jobRepository.SetJobCategoriesAsync(job.JobId, dto.CategoryId);

                if (dto.Skills != null)
                    await _jobRepository.SetJobSkillsAsync(job.JobId, dto.Skills);

                await tx.CommitAsync();
            }

            return true;
        }

        // ==== Delete ====
        public async Task<bool> DeleteJobAsync(int jobId, int ownerUserId)
        {
            var job = await _jobRepository.GetJobByIdAsync(jobId);
            if (job == null) return false;

            if (!await CanManageJobsAsync(ownerUserId, job.CompanyId))
                throw new UnauthorizedAccessException("Not allowed to delete jobs for this company.");

            await _jobRepository.DeleteJobAsync(job);
            return true;
        }

        // ==== Update status only ====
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

        // ==== Search & latest ====
        public async Task<List<JobSummaryDto>> SearchJobsAsync(
         JobSearchDto filter,
         int? viewerUserId = null,
         bool excludeOwned = true)
        {
            var jobs = await _jobRepository.SearchJobsAsync(filter);

            // استثناء وظائف الشركات المملوكة للـViewer (مالك فقط)
            if (excludeOwned && viewerUserId.HasValue)
            {
                var ownedIds = await GetOwnedCompanyIdsAsync(viewerUserId.Value);
                if (ownedIds.Count > 0)
                    jobs = jobs.Where(j => !ownedIds.Contains(j.CompanyId)).ToList();
            }

            return jobs.Select(j => new JobSummaryDto
            {
                JobId = j.JobId,
                Title = j.Title,
                CompanyName = j.Company?.CompanyName ?? "",
                LocationCity = j.LocationCity,
                JobType = j.JobType,
                ExperienceLevel = j.ExperienceLevel,
                JobStatus = j.JobStatus,
                PostedAt = j.PostedAt,
                SalaryMin = j.SalaryMin,
                SalaryMax = j.SalaryMax,
                IsRemote = j.IsRemote
            }).ToList();
        }

        public async Task<List<JobSummaryDto>> GetLatestJobsAsync(
            int count,
            int? viewerUserId = null,
            bool excludeOwned = true)
        {
            await _jobRepository.ExpireJobsAsync(DateTime.UtcNow);

            var jobs = await _jobRepository.GetLatestJobsAsync(count);

            if (excludeOwned && viewerUserId.HasValue)
            {
                var ownedIds = await GetOwnedCompanyIdsAsync(viewerUserId.Value);
                if (ownedIds.Count > 0)
                    jobs = jobs.Where(j => !ownedIds.Contains(j.CompanyId)).ToList();
            }

            return jobs.Select(j => new JobSummaryDto
            {
                JobId = j.JobId,
                Title = j.Title,
                CompanyName = j.Company?.CompanyName ?? "",
                LocationCity = j.LocationCity,
                JobType = j.JobType,
                ExperienceLevel = j.ExperienceLevel,
                JobStatus = j.JobStatus,
                PostedAt = j.PostedAt,
                SalaryMin = j.SalaryMin,
                SalaryMax = j.SalaryMax,
                IsRemote = j.IsRemote
            }).ToList();
        }



        public Task<List<JobSummaryDto>> GetJobsByIdsAsync(IEnumerable<int> ids)
            => _jobRepository.GetJobSummariesByIdsAsync(ids);

        // ==== Mapper ====
        private static JobDetailDto MapToDetail(Job job) => new JobDetailDto
        {
            JobId = job.JobId,
            CompanyId = job.CompanyId,                               // ✅ أضفناها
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
            Categories = job.Categories?.Select(c => c.CategoryName).ToList() ?? new(),
            Skills = job.JobSkills?
                .Select(js => js.Skill != null ? js.Skill.SkillName : null)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new(),
            // IsOwnerOfCompany سيُضبط بعد هذه الخطوة
        };


        // ===== Saved Jobs (per user) =====
        public Task SaveJobForUserAsync(int userId, int jobId)
            => _jobRepository.SaveJobForUserAsync(userId, jobId);

        public Task UnsaveJobForUserAsync(int userId, int jobId)
            => _jobRepository.UnsaveJobForUserAsync(userId, jobId);

        public async Task<List<JobSummaryDto>> GetSavedJobsForUserAsync(int userId)
        {
            var ids = await _jobRepository.GetSavedJobIdsForUserAsync(userId);
            if (ids == null || ids.Count == 0) return new List<JobSummaryDto>();

            var list = await _jobRepository.GetJobSummariesByIdsAsync(ids);
            // علّمها محفوظة
            foreach (var j in list) j.IsSaved = true;
            return list;
        }

        public Task<HashSet<int>> GetSavedJobIdsForUserAsync(int userId)
            => _jobRepository.GetSavedJobIdsForUserAsync(userId);





        private async Task<bool> IsOwnerOfCompanyAsync(int userId, int companyId)
        {
            var roles = await _companyUserRepository.GetCompanyRolesForUserAsync(userId);

            return roles.Any(r =>
                r.RoleName.Equals("Owner", StringComparison.OrdinalIgnoreCase) &&
                r.CompanyId.HasValue &&
                r.CompanyId.Value == companyId);
        }

        private async Task<HashSet<int>> GetOwnedCompanyIdsAsync(int userId)
        {
            var roles = await _companyUserRepository.GetCompanyRolesForUserAsync(userId);

            return roles
                .Where(r => r.RoleName.Equals("Owner", StringComparison.OrdinalIgnoreCase)
                         && r.CompanyId.HasValue)       
                .Select(r => r.CompanyId!.Value)        
                .ToHashSet();                           
        }


    }

}
