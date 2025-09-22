using PlatformJobsApi.DTOs.Role;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IRoleService
    {
        Task<IReadOnlyList<RoleOptionDto>> GetCompanyAssignableRolesAsync(int companyId, int currentUserId);
    }
}
