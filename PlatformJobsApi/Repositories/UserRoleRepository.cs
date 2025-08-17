using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class UserRoleRepository : IUserRoleRepository
    {
        private readonly PlatformJobsContext _context;

        public UserRoleRepository(PlatformJobsContext context)
        {
            _context = context;
        }

        public async Task<Role?> GetRoleByNameAsync(string roleName)
        {
            return await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName);
        }

        public async Task<Role?> GetRoleByIdAsync(int roleId)     // ⬅️ جديد
      => await _context.Roles.FirstOrDefaultAsync(r => r.RoleId == roleId);

        public async Task AddUserRoleAsync(UserRole userRole)
        {
            _context.UserRoles.Add(userRole);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Role>> GetSystemRolesForUserAsync(int userId)
        {
            return await _context.UserRoles
                .Where(ur => ur.UserId == userId && ur.RevokedAt == null)
                .Include(ur => ur.Role)
                .Where(ur => ur.Role.RoleScope == "System")
                .Select(ur => ur.Role)
                .ToListAsync();
        }

    }

}