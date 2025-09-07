using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class CompanyUserRepository : ICompanyUserRepository
    {
        private readonly PlatformJobsContext _context;

        public CompanyUserRepository(PlatformJobsContext context)
        {
            _context = context;
        }

        public async Task AddUserToCompanyAsync(CompanyUser companyUser)
        {
            _context.CompanyUsers.Add(companyUser);
            await _context.SaveChangesAsync();
        }
        public async Task<List<RoleDto>> GetCompanyRolesForUserAsync(int userId)
        {
            return await _context.CompanyUsers
                .Where(cu => cu.UserId == userId)
                .Select(cu => new RoleDto
                {
                    CompanyId = cu.CompanyId,
                    RoleName = cu.Role.RoleName,
                    RoleScope = cu.Role.RoleScope
                })
                .ToListAsync();
        }
        public async Task<bool> RemoveUserFromCompanyAsync(int companyId, int companyUserId)
        {
            var entity = await _context.CompanyUsers
                .FirstOrDefaultAsync(cu => cu.CompanyUserId == companyUserId && cu.CompanyId == companyId);

            if (entity == null) return false;

            _context.CompanyUsers.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

    }

}
