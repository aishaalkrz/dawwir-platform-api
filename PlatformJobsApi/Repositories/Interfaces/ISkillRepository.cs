using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{

    public interface ISkillRepository
    {
        Task<List<Skill>> SearchAsync(string q, int take = 20);
        Task<List<Skill>> EnsureAsync(List<string> names);
        Task<Skill?> GetByIdAsync(int id);
        Task<List<Skill>> GetByIdsAsync(IEnumerable<int> ids);
    }
}
