using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface ICompanyRepository
    {
        // --- Checks (للاستخدام وقت الإنشاء) ---
        Task<bool> CompanyNameExistsAsync(string name);
        Task<bool> EmailExistsAsync(string email);

        // --- CRUD ---
        Task<Company> AddCompanyAsync(Company company);
        Task<Company?> GetCompanyByIdAsync(int companyId);
        Task<Company?> GetCompanyByIdWithIncludesAsync(int companyId); // Jobs, CompanyUsers عند الحاجة
        Task<Company> UpdateCompanyAsync(Company company);
        Task<bool> DeleteCompanyAsync(int companyId); // اختياري حسب السياسة

        // --- Lists / Summaries ---
        Task<IEnumerable<Company>> GetAllCompaniesAsync();     // للقوائم العامة/الإدارة
        Task<IEnumerable<Company>> GetCompanySummariesAsync(); // بيانات خفيفة للكروت/القوائم
        Task<Company?> GetCompanyDetailAsync(int companyId);   // تفاصيل صفحة الشركة

        // --- Stats (للعرض في التفاصيل) ---
        Task<(int JobsCount, int TeamCount, double? AvgRating)> GetCompanyStatsAsync(int companyId);



        Task<bool> IsOwnerOfCompanyAsync(int userId, int companyId);
        Task<int[]> GetOwnedCompanyIdsAsync(int userId);

        Task<int?> GetCompanyApplicationsCountAsync(int companyId);
    }
}
