using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IUserRoleRepository
    {
        Task AddUserRoleAsync(UserRole userRole);
        Task<Role?> GetRoleByNameAsync(string roleName);

        Task<List<Role>> GetSystemRolesForUserAsync(int userId);
    }
}
