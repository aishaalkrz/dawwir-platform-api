using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Jobs;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IJobService
    {
        Task<JobDetailDto> CreateJobAsync(int ownerUserId, int companyId, CreateJobRequestDto dto);
        Task<JobDetailDto?> GetJobByIdAsync(int jobId, int? viewerUserId = null);
        Task<PagedResult<JobSummaryDto>> GetCompanyJobsAsync(int companyId, JobQuery q);
        Task<bool> UpdateJobAsync(int jobId, int ownerUserId, UpdateJobRequestDto dto);
        Task<bool> DeleteJobAsync(int jobId, int ownerUserId);
        Task<bool> UpdateJobStatusAsync(int jobId, int ownerUserId, UpdateJobStatusDto dto);
        Task<List<JobSummaryDto>> SearchJobsAsync(
            JobSearchDto filter,
            int? viewerUserId = null,
            bool excludeOwned = true);

        Task<List<JobSummaryDto>> GetLatestJobsAsync(
            int count,
            int? viewerUserId = null,
            bool excludeOwned = true);

        Task<List<JobSummaryDto>> GetJobsByIdsAsync(IEnumerable<int> ids);


        Task SaveJobForUserAsync(int userId, int jobId);
        Task UnsaveJobForUserAsync(int userId, int jobId);
        Task<List<JobSummaryDto>> GetSavedJobsForUserAsync(int userId);
        Task<HashSet<int>> GetSavedJobIdsForUserAsync(int userId);




    }
}
