using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class CompanyRepository : ICompanyRepository
    {
        private readonly PlatformJobsContext _context;

        public CompanyRepository(PlatformJobsContext context)
        {
            _context = context;
        }

        // --- Checks ---
        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _context.Companies.AnyAsync(c => c.Email == email);
        }

        public async Task<bool> CompanyNameExistsAsync(string name)
        {
            return await _context.Companies.AnyAsync(c => c.CompanyName == name);
        }

        // --- CRUD ---
        public async Task<Company> AddCompanyAsync(Company company)
        {
            _context.Companies.Add(company);
            await _context.SaveChangesAsync();
            return company;
        }

        public async Task<Company?> GetCompanyByIdAsync(int companyId)
        {
            return await _context.Companies
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);
        }

        public async Task<Company?> GetCompanyByIdWithIncludesAsync(int companyId)
        {
            return await _context.Companies
                .Include(c => c.Jobs)
                .Include(c => c.CompanyUsers)
                    .ThenInclude(cu => cu.User)
                .Include(c => c.CompanyUsers)
                    .ThenInclude(cu => cu.Role)
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);
            
    
        }

        public async Task<Company> UpdateCompanyAsync(Company company)
        {
            _context.Companies.Update(company);
            await _context.SaveChangesAsync();
            return company;
        }

        public async Task<bool> DeleteCompanyAsync(int companyId)
        {
            var company = await _context.Companies.FindAsync(companyId);
            if (company == null)
                return false;

            _context.Companies.Remove(company);
            await _context.SaveChangesAsync();
            return true;
        }

        // --- Lists / Summaries ---
        public async Task<IEnumerable<Company>> GetAllCompaniesAsync()
        {
            return await _context.Companies.ToListAsync();
        }

        public async Task<IEnumerable<Company>> GetCompanySummariesAsync()
        {
            // يمكنك تخصيص Select لإرجاع بيانات أقل (مثلاً: Id + Name + Industry + LogoUrl)
            return await _context.Companies
                .Select(c => new Company
                {
                    CompanyId = c.CompanyId,
                    CompanyName = c.CompanyName,
                    Industry = c.Industry,
                    AddressCity = c.AddressCity,
                    LogoUrl = c.LogoUrl
                })
                .ToListAsync();
        }

        public async Task<Company?> GetCompanyDetailAsync(int companyId)
        {
            return await _context.Companies
                .Include(c => c.Jobs)
                .Include(c => c.CompanyUsers)
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);
        }

        // --- Stats ---
        public async Task<(int JobsCount, int TeamCount, double? AvgRating)> GetCompanyStatsAsync(int companyId)
        {
            var company = await _context.Companies
                .Include(c => c.Jobs)
                .Include(c => c.CompanyUsers)
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);

            if (company == null)
                return (0, 0, null);

            int jobsCount = company.Jobs?.Count ?? 0;
            int teamCount = company.CompanyUsers?.Count ?? 0;
            double? avgRating = null; // ضع حساب التقييم إذا كان عندك جدول Reviews/Feedback

            return (jobsCount, teamCount, avgRating);
        }


        private async Task<int> GetOwnerRoleIdAsync()
        {
            // يعتمد على Role.Name = "Owner" (حسّاس لحالة الحروف؟ استعمل NormalizedName لو موجود)
            var roleId = await _context.Roles
                .Where(r => r.RoleName == "Owner")
                .Select(r => r.RoleId)
                .FirstOrDefaultAsync();

            if (roleId == 0)
            {
                // فfallback لو ما فيه Role بالاسم (اختياري: اقرأ من إعدادات)
                // throw new InvalidOperationException("OWNER_ROLE_NOT_FOUND");
            }
            return roleId;
        }

        public async Task<bool> IsOwnerOfCompanyAsync(int userId, int companyId)
        {
            var ownerRoleId = await GetOwnerRoleIdAsync();
            return await _context.CompanyUsers.AsNoTracking()
                .AnyAsync(cu => cu.UserId == userId
                             && cu.CompanyId == companyId
                             && (cu.Role.RoleName == "Owner"
                                 || (ownerRoleId != 0 && cu.RoleId == ownerRoleId)));
        }

        public async Task<int[]> GetOwnedCompanyIdsAsync(int userId)
        {
            var ownerRoleId = await GetOwnerRoleIdAsync();
            return await _context.CompanyUsers.AsNoTracking()
                .Where(cu => cu.UserId == userId
                          && (cu.Role.RoleName == "Owner"
                              || (ownerRoleId != 0 && cu.RoleId == ownerRoleId)))
                .Select(cu => cu.CompanyId)
                .Distinct()
                .ToArrayAsync();
        }

        public async Task<int?> GetCompanyApplicationsCountAsync(int companyId)
        {
            // تأكد من وجود الشركة
            var exists = await _context.Companies.AnyAsync(c => c.CompanyId == companyId);
            if (!exists) return null;

            // حساب عدد الطلبات من جميع الوظائف التابعة للشركة
            var count = await _context.Orders
                .Where(jo => jo.Job.CompanyId == companyId)
                .CountAsync();

            return count;
        }
    }
}
