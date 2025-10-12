using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IAdminTimeSeriesRepository
    {
        Task<AdminTimeSeriesResponse> GetLastNDaysAsync(int days, CancellationToken ct = default);
    }
}
