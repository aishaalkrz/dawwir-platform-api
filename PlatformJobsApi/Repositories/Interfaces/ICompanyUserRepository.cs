using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface ICompanyUserRepository
    {
        Task AddUserToCompanyAsync(CompanyUser companyUser);
    }
}
