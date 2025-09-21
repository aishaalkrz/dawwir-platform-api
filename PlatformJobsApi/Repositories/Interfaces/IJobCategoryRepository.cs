using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IJobCategoryRepository
    {
        Task<List<JobCategory>> GetAllAsync();
        Task<List<JobCategory>> SearchAsync(string q, int take = 20);
        Task<List<JobCategory>> EnsureAsync(List<string> names);
        Task<JobCategory?> GetByIdAsync(int id);
        Task<List<JobCategory>> GetByIdsAsync(IEnumerable<int> ids);
    }
}
