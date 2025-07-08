using PlatformJobsApi.DTOs.Jobs;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;
using System;

namespace PlatformJobsApi.Services
{
    public class JobService : IJobService
    {
        private readonly IJobRepository _jobRepository;
        private readonly ICompanyUserRepository _companyUserRepository;

        public JobService(IJobRepository jobRepository, ICompanyUserRepository companyUserRepository)
        {
            _jobRepository = jobRepository;
            _companyUserRepository = companyUserRepository;
        }

        public async Task<JobDetailDto> CreateJobAsync(int ownerUserId, int companyId, CreateJobRequestDto dto)
        {
            var isOwner = (await _companyUserRepository.GetCompanyRolesForUserAsync(ownerUserId))
                .Any(r => r.CompanyId == companyId && r.RoleName == "Owner");

            if (!isOwner)
                throw new UnauthorizedAccessException("Only company owners can create jobs.");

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

            return new JobDetailDto
            {
                JobId = job.JobId,
                Title = job.Title,
                CompanyName = job.Company?.CompanyName,
                LocationCity = job.LocationCity,
                LocationState = job.LocationState,
                LocationCountry = job.LocationCountry,
                IsRemote = job.IsRemote,
                JobType = job.JobType,
                ExperienceLevel = job.ExperienceLevel,
                EducationLevel = job.EducationLevel,
                JobStatus = job.JobStatus,
                PostedAt = job.PostedAt,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                Description = job.Description,
                Benefits = job.Benefits,
                LanguagesRequired = job.LanguagesRequired,
                Skills = null,      
                Categories = null   
            };
        }


        public async Task<List<JobSummaryDto>> GetCompanyJobsAsync(int companyId)
        {
            var jobs = await _jobRepository.GetJobsByCompanyIdAsync(companyId);
            return jobs.Select(job => new JobSummaryDto
            {
                JobId = job.JobId,
                Title = job.Title,
                CompanyName = job.Company?.CompanyName,
                LocationCity = job.LocationCity,
                JobType = job.JobType,
                ExperienceLevel = job.ExperienceLevel,
                JobStatus = job.JobStatus,
                IsRemote = job.IsRemote,
                PostedAt = job.PostedAt,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax
            }).ToList();
        }

        public async Task<JobDetailDto?> GetJobByIdAsync(int jobId)
        {
            var job = await _jobRepository.GetJobByIdAsync(jobId);
            if (job == null) return null;

            return new JobDetailDto
            {
                JobId = job.JobId,
                Title = job.Title,
                CompanyName = job.Company?.CompanyName,
                JobType = job.JobType,
                ExperienceLevel = job.ExperienceLevel,
                EducationLevel = job.EducationLevel,
                JobStatus = job.JobStatus,
                IsRemote = job.IsRemote,
                PostedAt = job.PostedAt,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                Description = job.Description
            };
        }

        public async Task<bool> UpdateJobAsync(int jobId, int ownerUserId, UpdateJobRequestDto dto)
        {
            var job = await _jobRepository.GetJobByIdAsync(jobId);
            if (job == null) return false;

            var isOwner = (await _companyUserRepository.GetCompanyRolesForUserAsync(ownerUserId))
                .Any(r => r.CompanyId == job.CompanyId && r.RoleName == "Owner");

            if (!isOwner)
                throw new UnauthorizedAccessException("Only company owners can update jobs.");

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
            return true;
        }

        public async Task<bool> DeleteJobAsync(int jobId, int ownerUserId)
        {
            var job = await _jobRepository.GetJobByIdAsync(jobId);
            if (job == null) return false;

            var isOwner = (await _companyUserRepository.GetCompanyRolesForUserAsync(ownerUserId))
                .Any(r => r.CompanyId == job.CompanyId && r.RoleName == "Owner");

            if (!isOwner)
                throw new UnauthorizedAccessException("Only company owners can delete jobs.");

            await _jobRepository.DeleteJobAsync(job);
            return true;
        }


        public async Task<bool> UpdateJobStatusAsync(int jobId, int ownerUserId, UpdateJobStatusDto dto)
        {
            var job = await _jobRepository.GetJobByIdAsync(jobId);
            if (job == null) return false;

            var isOwner = (await _companyUserRepository.GetCompanyRolesForUserAsync(ownerUserId))
               .Any(r => r.CompanyId == job.CompanyId && r.RoleName == "Owner");

            if (!isOwner)
                throw new UnauthorizedAccessException("Only company owners can change job status.");

            job.JobStatus = dto.JobStatus;
            await _jobRepository.UpdateJobAsync(job);
            return true;
        }
        //search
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



    }

}
