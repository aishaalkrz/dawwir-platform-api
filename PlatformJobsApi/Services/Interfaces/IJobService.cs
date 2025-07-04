using PlatformJobsApi.DTOs.Jobs;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IJobService
    {
        Task<JobDto> CreateJobAsync(int ownerUserId, int companyId, CreateJobRequestDto dto);
        Task<List<JobDto>> GetCompanyJobsAsync(int companyId);
        Task<JobDto?> GetJobByIdAsync(int jobId);
        Task<bool> UpdateJobAsync(int jobId, int ownerUserId, UpdateJobRequestDto dto);
        Task<bool> DeleteJobAsync(int jobId, int ownerUserId);
    }
}
