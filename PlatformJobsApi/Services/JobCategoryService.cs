using PlatformJobsApi.DTOs.Lookups;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class JobCategoryService : IJobCategoryService
    {
        private readonly IJobCategoryRepository _repo;
        public JobCategoryService(IJobCategoryRepository repo) => _repo = repo;

        public async Task<List<JobCategoryDto>> GetAllAsync()
        {
            var list = await _repo.GetAllAsync();
            return list.Select(c => new JobCategoryDto { CategoryId = c.CategoryId, CategoryName = c.CategoryName }).ToList();
        }

        public async Task<List<JobCategoryDto>> SearchAsync(string q, int take = 20)
        {
            var list = await _repo.SearchAsync(q, take);
            return list.Select(c => new JobCategoryDto { CategoryId = c.CategoryId, CategoryName = c.CategoryName }).ToList();
        }

        public async Task<List<JobCategoryDto>> EnsureAsync(List<string> names)
        {
            var list = await _repo.EnsureAsync(names);
            return list.Select(c => new JobCategoryDto { CategoryId = c.CategoryId, CategoryName = c.CategoryName }).ToList();
        }
    }
}
