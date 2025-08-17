using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface ICompanyRepository
    {
        // (تُستخدم في Auth)
        Task<bool> CompanyNameExistsAsync(string name);
        Task<bool> EmailExistsAsync(string email);
        Task<Company> AddCompanyAsync(Company company);

        // ✅ إضافات للـ Company Management:
        Task<Company?> GetByIdAsync(int companyId);
        Task<Company?> GetByIdWithIncludesAsync(int companyId);  // Jobs, CompanyUsers عند الحاجة
        Task UpdateAsync(Company company);

        Task<List<Company>> GetAllAsync(); // لقوائم/كروت الشركات

        // إحصائيات خفيفة للـ CompanyDetailDto
        Task<(int JobsCount, int TeamCount, double? AvgRating)> GetCompanyStatsAsync(int companyId);

        // (اختياري) نسخ آمنة مع استثناء شركة معيّنة عند التحديث
        Task<bool> CompanyNameExistsAsync(string name, int excludeCompanyId);
        Task<bool> EmailExistsAsync(string email, int excludeCompanyId);
    }
}
