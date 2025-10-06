using PlatformJobsApi.DTOs.Common;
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
        Task<int> ExpireJobsAsync(DateTime now);

        Task<List<Job>> GetJobsByCompanyIdAsync(int companyId);

        Task SetJobCategoriesAsync(int jobId, IEnumerable<int> categoryIds);

        // لو عندك SearchJobsAsync موجود إبقه كما هو
        Task<List<Job>> SearchJobsAsync(JobSearchDto filter);

        Task<List<Job>> GetLatestJobsAsync(int count);

        Task<PagedResult<JobSummaryDto>> GetCompanyJobsPageAsync(int companyId, JobQuery q);
        Task SetJobSkillsAsync(int jobId, IEnumerable<JobSkillInputDto> inputs);

        Task<List<JobSummaryDto>> GetJobSummariesByIdsAsync(IEnumerable<int> ids);

        Task<HashSet<int>> GetSavedJobIdsForUserAsync(int userId);
        Task SaveJobForUserAsync(int userId, int jobId);
        Task UnsaveJobForUserAsync(int userId, int jobId);
        Task<List<Job>> GetJobsByIdsRawAsync(IEnumerable<int> ids); // لو بدك ترجّع Jobs وتعمل لها mapping في الخدمة
    }
}
