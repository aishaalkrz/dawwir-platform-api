using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IAdminCompanyRepository
    {
        Task<PagedResult<AdminCompanyListItemDto>> GetCompaniesAsync(AdminCompanyListRequest req, CancellationToken ct);
        Task<AdminCompanyDetailDto?> GetCompanyAsync(int companyId, CancellationToken ct);
        Task<bool> SetStatusAsync(int companyId, string companyStatus, string? reason, CancellationToken ct);
    }
}
