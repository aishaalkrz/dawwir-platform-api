using PlatformJobsApi.DTOs.UserProfile;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IProfileCompletenessService
    {
        Task<ProfileCompletenessDto> GetForUserAsync(int userId, CancellationToken ct = default);
        Task EnsureCanApplyAsync(int userId, CancellationToken ct = default);
    }
}
