// ICompanyService.cs
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.DTOs.UserProfile;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface ICompanyService
    {
        Task<CompanyDetailDto?> GetCompanyByIdAsync(int companyId);
        Task<IEnumerable<CompanySummaryDto>> GetCompaniesAsync();

        Task<CompanyDetailDto?> UpdateCompanyAsync(int companyId, UpdateCompanyDto dto, int actorUserId);
        Task<bool> DeleteCompanyAsync(int companyId, int actorUserId);

        Task<bool> ChangeCompanyNameAsync(int companyId, ChangeCompanyNameDto dto, int actorUserId);
        Task<bool> AddCompanyUserAsync(int companyId, AddCompanyUserDto dto, int actorUserId);
        Task<IEnumerable<CompanyTeamMemberDto>?> GetCompanyTeamAsync(int companyId);
        Task<bool> RemoveCompanyUserAsync(int companyId, int companyUserId, int actorUserId);

        Task<PagedResult<CompanyTeamMemberDto>?> GetCompanyTeamPagedAsync(
            int companyId, int pageIndex, int pageSize, string? search, string sortBy, string sortDir);

        Task<int?> GetCompanyTeamCountAsync(int companyId);

        Task<CompanyDetailDto?> UpdateCompanyLogoAsync(int companyId, IFormFile file, int actorUserId);


        Task<bool> UpdateCompanyUserAsync(int companyId, int companyUserId, UpdateCompanyUserRoleDto dto, int actorUserId);
        Task<UserProfileDto?> GetCompanyUserProfileAsync(int companyId, int userId, int actorUserId);



        Task<bool> IsOwnerOfCompanyAsync(int userId, int companyId);
        Task<int[]> GetOwnedCompanyIdsAsync(int userId);

        Task<int?> GetCompanyApplicationsCountAsync(int companyId);




    }
}
