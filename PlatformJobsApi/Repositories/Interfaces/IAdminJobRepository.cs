using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IAdminJobRepository
    {
        Task<PagedResult<AdminJobListItemDto>> GetJobsAsync(AdminJobListRequest req, CancellationToken ct);
        Task<AdminJobDetailDto?> GetJobAsync(int jobId, int companyId, CancellationToken ct);
        Task<bool> SetStatusAsync(int jobId, int companyId, string status, CancellationToken ct);
    }
}
