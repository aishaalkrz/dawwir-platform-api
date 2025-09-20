// ICompanyService.cs
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Companies;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface ICompanyService
    {
        Task<CompanyDetailDto?> GetCompanyByIdAsync(int companyId);
        Task<IEnumerable<CompanySummaryDto>> GetCompaniesAsync();

        Task<CompanyDetailDto> CreateCompanyAsync(CreateCompanyRequestDto dto, int ownerUserId);
        Task<CompanyDetailDto?> UpdateCompanyAsync(int companyId, UpdateCompanyDto dto, int actorUserId);
        Task<bool> DeleteCompanyAsync(int companyId, int actorUserId);

        Task<bool> ChangeCompanyNameAsync(int companyId, ChangeCompanyNameDto dto, int actorUserId);
        Task<bool> AddCompanyUserAsync(int companyId, AddCompanyUserDto dto, int actorUserId);
        Task<IEnumerable<CompanyTeamMemberDto>?> GetCompanyTeamAsync(int companyId);
        Task<bool> RemoveCompanyUserAsync(int companyId, int companyUserId, int actorUserId);

        // هاتان الدالتان هما اللتان يستخدمهما الـController والـAngular
        Task<PagedResult<CompanyTeamMemberDto>?> GetCompanyTeamPagedAsync(
            int companyId, int pageIndex, int pageSize, string? search, string sortBy, string sortDir);

        Task<int?> GetCompanyTeamCountAsync(int companyId);
    }
}
