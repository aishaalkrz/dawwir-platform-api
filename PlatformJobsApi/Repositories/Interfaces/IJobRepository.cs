using PlatformJobsApi.DTOs.Jobs;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IJobRepository
    {
        Task<Job> AddJobAsync(Job job);
        Task UpdateJobAsync(Job job);
        Task DeleteJobAsync(Job job);

        Task<Job?> GetJobByIdAsync(int jobId,
            bool includeCompany = false,
            bool includeCategories = false,
            bool includeSkills = false);

        Task<List<Job>> GetJobsByCompanyIdAsync(int companyId);

        Task SetJobCategoriesAsync(int jobId, IEnumerable<int> categoryIds);
        Task SetJobSkillsAsync(int jobId, IEnumerable<int> skillIds);

        // لو عندك SearchJobsAsync موجود إبقه كما هو
        Task<List<Job>> SearchJobsAsync(JobSearchDto filter);

        Task<List<Job>> GetLatestJobsAsync(int count);


        Task SetJobSkillsAsync(int jobId, IEnumerable<JobSkillInputDto> inputs);
    }
}
