using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface ICompanyUserRepository
    {
        Task AddUserToCompanyAsync(CompanyUser companyUser);

        Task<List<RoleDto>> GetCompanyRolesForUserAsync(int userId);

    }
}
