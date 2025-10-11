using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface ICompanyUserRepository
    {
        Task AddUserToCompanyAsync(CompanyUser companyUser);

        Task<List<RoleDto>> GetCompanyRolesForUserAsync(int userId);

        // NEW: إزالة عضو من شركة محددة
        Task<bool> RemoveUserFromCompanyAsync(int companyId, int companyUserId);

        Task<List<CompanyTeamMemberDto>> GetCompanyTeamAsync(
                    int companyId, int page, int pageSize, string? search, string? sort, bool desc);

        Task<int> GetCompanyTeamCountAsync(int companyId, string? search);

        IQueryable<CompanyUser> QueryCompanyUsers(int companyId);
        Task<int> CountCompanyUsersAsync(int companyId);
        Task<bool> UpdateUserRoleAsync(int companyUserId, int newRoleId);
        Task<IReadOnlyList<int>> GetCompaniesWhereUserIsSoleOwnerAsync(int userId);


        Task<int?> GetRoleIdByNameAsync(string roleName);
        Task<bool> IsUserInCompanyAsync(int companyId, int userId);




    }
}
