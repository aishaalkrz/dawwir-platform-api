using PlatformJobsApi.DTOs.Lookups;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IJobCategoryService
    {
        Task<List<JobCategoryDto>> GetAllAsync();
        Task<List<JobCategoryDto>> SearchAsync(string q, int take = 20);
        Task<List<JobCategoryDto>> EnsureAsync(List<string> names);
    }
}
