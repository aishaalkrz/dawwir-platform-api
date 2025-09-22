using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IRoleRepository
    {
        Task<RoleDto?> GetRoleByNameAsync(string roleName);
        Task<RoleDto?> GetRoleByIdAsync(int roleId);
        Task<IEnumerable<RoleDto>> GetAllRolesAsync();
        Task<bool> RoleExistsAsync(string roleName);

        Task<List<Role>> GetCompanyAssignableRolesAsync();
    }
}
