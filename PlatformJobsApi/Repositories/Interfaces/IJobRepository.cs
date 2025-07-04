using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IJobRepository
    {
        Task<Job> AddJobAsync(Job job);
        Task<Job?> GetJobByIdAsync(int jobId);
        Task<List<Job>> GetJobsByCompanyIdAsync(int companyId);
        Task UpdateJobAsync(Job job);
        Task DeleteJobAsync(Job job);
    }
}
