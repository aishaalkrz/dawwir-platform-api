using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class RoleRepository : IRoleRepository
    {
        private readonly PlatformJobsContext _db;

        public RoleRepository(PlatformJobsContext db)
        {
            _db = db;
        }

        public async Task<RoleDto?> GetRoleByNameAsync(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName)) return null;

            var r = await _db.Roles.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.RoleName == roleName);
            return r is null ? null : ToDto(r);
        }

        public async Task<RoleDto?> GetRoleByIdAsync(int roleId)
        {
            var r = await _db.Roles.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.RoleId == roleId);
            return r is null ? null : ToDto(r);
        }

        public async Task<IEnumerable<RoleDto>> GetAllRolesAsync()
        {
            var list = await _db.Roles.AsNoTracking().ToListAsync();
            return list.Select(ToDto).ToList();
        }

        public async Task<bool> RoleExistsAsync(string roleName)
            => await _db.Roles.AsNoTracking().AnyAsync(x => x.RoleName == roleName);

        // Mapping
        private static RoleDto ToDto(Role r) => new()
        {
            RoleName = r.RoleName,
            RoleScope = r.RoleScope,
            CompanyId = null // System/Company يحدده المستهلك لاحقًا إن لزم
        };

        public Task<List<Role>> GetCompanyAssignableRolesAsync() =>
            _db.Roles
                .Where(r => r.RoleScope == "Company")
                .OrderBy(r => r.RoleName)
                .ToListAsync();

        public Task<Role?> GetByIdAsync(int roleId) =>
            _db.Roles.FirstOrDefaultAsync(r => r.RoleId == roleId);
    }
}
