// Services/RoleService.cs
using PlatformJobsApi.DTOs.Role;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class RoleService : IRoleService
    {
        private readonly IRoleRepository _roles;

        public RoleService(IRoleRepository roles)
        {
            _roles = roles;
        }

        public async Task<IReadOnlyList<RoleOptionDto>> GetCompanyAssignableRolesAsync(int companyId, int currentUserId)
        {
            // مبدئيًا بدون تحقق صلاحيات لتبسيط الأمور. أضِف تحقق لاحقًا إن رغبت.
            var list = await _roles.GetCompanyAssignableRolesAsync();
            return list
                .Where(r => !string.Equals(r.RoleName, "Owner", StringComparison.OrdinalIgnoreCase)) // لا نسمح بتعيين Owner
                .OrderBy(r => r.RoleName)
                .Select(r => new RoleOptionDto
                {
                    Id = r.RoleId,
                    Name = r.RoleName,
                    Scope = r.RoleScope ?? "Company"
                })
                .ToList();
        }
    }
}
