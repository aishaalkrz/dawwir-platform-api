using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IAdminDashboardRepository
    {
        Task<AdminDashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default);

        Task<List<AdminTopCompanyDto>> GetTopCompaniesAsync(int top = 5, CancellationToken ct = default);
    }
}
