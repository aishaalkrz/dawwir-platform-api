using PlatformJobsApi.Data;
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
    }

}
