using PlatformJobsApi.DTOs.Jobs;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IJobService
    {
        Task<JobDetailDto> CreateJobAsync(int ownerUserId, int companyId, CreateJobRequestDto dto);
        Task<List<JobSummaryDto>> GetCompanyJobsAsync(int companyId);
        Task<JobDetailDto?> GetJobByIdAsync(int jobId);
        Task<bool> UpdateJobAsync(int jobId, int ownerUserId, UpdateJobRequestDto dto);
        Task<bool> DeleteJobAsync(int jobId, int ownerUserId);
        Task<bool> UpdateJobStatusAsync(int jobId, int ownerUserId, UpdateJobStatusDto dto);
        Task<List<JobSummaryDto>> SearchJobsAsync(JobSearchDto filter);

        Task<List<JobSummaryDto>> GetLatestJobsAsync(int count);

    }
}
