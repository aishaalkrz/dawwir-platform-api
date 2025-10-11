using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.DTOs.Companies;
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


        public async Task<List<CompanyTeamMemberDto>> GetCompanyTeamAsync(
               int companyId, int page, int pageSize, string? search, string? sort, bool desc)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 10;

            var q = _context.CompanyUsers
                .AsNoTracking()
                .Include(cu => cu.User)
                .Include(cu => cu.Role)
                .Where(cu => cu.CompanyId == companyId);

            // فلترة البحث على الاسم/الإيميل
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(cu =>
                    EF.Functions.Like(cu.User.FullName, $"%{term}%") ||
                    EF.Functions.Like(cu.User.Email, $"%{term}%"));
            }

            // ترتيب آمن (whitelist)
            var key = (sort ?? "FullName").ToLowerInvariant();
            switch (key)
            {
                case "rolename":
                    q = desc ? q.OrderByDescending(cu => cu.Role.RoleName)
                             : q.OrderBy(cu => cu.Role.RoleName);
                    break;
                case "joinedat":
                case "createdat": // احتياط لو سميتها كذلك في الـ Model
                    q = desc ? q.OrderByDescending(cu => cu.CreatedAt)
                             : q.OrderBy(cu => cu.CreatedAt);
                    break;
                default: // fullname
                    q = desc ? q.OrderByDescending(cu => cu.User.FullName)
                             : q.OrderBy(cu => cu.User.FullName);
                    break;
            }

            var skip = (page - 1) * pageSize;

            return await q
                .Skip(skip).Take(pageSize)
                .Select(cu => new CompanyTeamMemberDto
                {
                    CompanyUserId = cu.CompanyUserId,
                    UserId = cu.UserId,
                    FullName = cu.User.FullName,
                    Email = cu.User.Email,
                    RoleId = cu.RoleId,
                    RoleName = cu.Role.RoleName,
                    JoinedAt = cu.CreatedAt
                })
                .ToListAsync();
        }

        // ------------------- جديد: عدد الفريق فقط -------------------
        public async Task<int> GetCompanyTeamCountAsync(int companyId, string? search)
        {
            var q = _context.CompanyUsers
                .AsNoTracking()
                .Include(cu => cu.User)
                .Where(cu => cu.CompanyId == companyId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                q = q.Where(cu =>
                    EF.Functions.Like(cu.User.FullName, $"%{term}%") ||
                    EF.Functions.Like(cu.User.Email, $"%{term}%"));
            }

            return await q.CountAsync();
        }
    
        

    public IQueryable<CompanyUser> QueryCompanyUsers(int companyId) =>
    _context.CompanyUsers.AsNoTracking()
        .Include(cu => cu.User)
        .Include(cu => cu.Role)
        .Where(cu => cu.CompanyId == companyId);

        public Task<int> CountCompanyUsersAsync(int companyId) =>
            _context.CompanyUsers.CountAsync(cu => cu.CompanyId == companyId);

        //  تحديث دور عضو في الشركة 
        public async Task<bool> UpdateUserRoleAsync(int companyUserId, int newRoleId)
        {
            var entity = await _context.CompanyUsers
                .FirstOrDefaultAsync(cu => cu.CompanyUserId == companyUserId);

            if (entity == null) return false;

            entity.RoleId = newRoleId;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IReadOnlyList<int>> GetCompaniesWhereUserIsSoleOwnerAsync(int userId)
        {
            // نفترض أن دور "Owner" اسمه Owner وبـ role_scope = "Company"
            var ownerRoleId = await _context.Roles
                .Where(r => r.RoleName == "Owner" && r.RoleScope == "Company")
                .Select(r => r.RoleId)
                .FirstOrDefaultAsync();

            if (ownerRoleId == 0) return Array.Empty<int>();

            var q = from cu in _context.CompanyUsers
                    where cu.RoleId == ownerRoleId
                    group cu by cu.CompanyId into g
                    where g.Count() == 1 && g.Any(x => x.UserId == userId)
                    select g.Key;

            return await q.ToListAsync();
        }
        public async Task<int?> GetRoleIdByNameAsync(string roleName)
        {
            return await _context.Roles
                .Where(r => r.RoleName == roleName)
                .Select(r => (int?)r.RoleId)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> IsUserInCompanyAsync(int companyId, int userId)
        {
            return await _context.CompanyUsers
                .AnyAsync(cu => cu.CompanyId == companyId && cu.UserId == userId);
        }


    }

}
