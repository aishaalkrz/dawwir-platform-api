using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface ICompanyRepository
    {
        Task<bool> CompanyNameExistsAsync(string name);
        Task<bool> EmailExistsAsync(string email);
        Task<Company> AddCompanyAsync(Company company);
    }
}
