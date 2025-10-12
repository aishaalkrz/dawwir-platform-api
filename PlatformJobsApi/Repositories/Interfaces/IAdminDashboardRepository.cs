using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IAdminDashboardRepository
    {
        Task<AdminDashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default);
    }
}
