using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface ICompanyRepository
    {
        Task<bool> CompanyNameExistsAsync(string name);
        Task AddCompanyAsync(Company company);
    }
}
