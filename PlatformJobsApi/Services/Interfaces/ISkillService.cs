using PlatformJobsApi.DTOs.Lookups;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface ISkillService
    {
        Task<List<SkillDto>> SearchAsync(string q, int take);
        Task<List<SkillDto>> EnsureAsync(IEnumerable<string> names);
    }
}
