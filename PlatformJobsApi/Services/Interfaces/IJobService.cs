using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Jobs;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IJobService
    {
        Task<JobDetailDto> CreateJobAsync(int ownerUserId, int companyId, CreateJobRequestDto dto);
        Task<PagedResult<JobSummaryDto>> GetCompanyJobsAsync(int companyId, JobQuery q);
        Task<JobDetailDto?> GetJobByIdAsync(int jobId);
        Task<bool> UpdateJobAsync(int jobId, int ownerUserId, UpdateJobRequestDto dto);
        Task<bool> DeleteJobAsync(int jobId, int ownerUserId);
        Task<bool> UpdateJobStatusAsync(int jobId, int ownerUserId, UpdateJobStatusDto dto);
        Task<List<JobSummaryDto>> SearchJobsAsync(JobSearchDto filter);

        Task<List<JobSummaryDto>> GetLatestJobsAsync(int count);

        Task<List<JobSummaryDto>> GetJobsByIdsAsync(IEnumerable<int> ids);


        Task SaveJobForUserAsync(int userId, int jobId);
        Task UnsaveJobForUserAsync(int userId, int jobId);
        Task<List<JobSummaryDto>> GetSavedJobsForUserAsync(int userId);
        Task<HashSet<int>> GetSavedJobIdsForUserAsync(int userId);




    }
}
