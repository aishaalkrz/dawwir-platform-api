using PlatformJobsApi.DTOs.Companies;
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


        Task<(List<CompanyListDto> Companies, int TotalCount)> GetCompaniesWithStatsAsync(
         CompanySearchParams searchParams);

        /// <summary>
        /// الحصول على تفاصيل الشركة الكاملة مع التقييمات والوظائف
        /// </summary>
        Task<CompanyDetailDto?> GetCompanyFullDetailsAsync(int companyId);

        /// <summary>
        /// الحصول على إحصائيات تقييمات الشركة
        /// </summary>
        Task<CompanyRatingStatsDto> GetCompanyRatingStatsAsync(int companyId);

        /// <summary>
        /// الحصول على مراجعات الشركة
        /// </summary>
        Task<List<CompanyReviewDto>> GetCompanyReviewsAsync(
            int companyId,
            int pageNumber = 1,
            int pageSize = 10);

        /// <summary>
        /// الحصول على وظائف الشركة النشطة
        /// </summary>
        Task<List<CompanyJobDto>> GetCompanyActiveJobsAsync(int companyId);

        /// <summary>
        /// التحقق من وجود تقييم للمستخدم على الشركة
        /// </summary>
        Task<CompanyReview?> GetUserReviewForCompanyAsync(int userId, int companyId);

        /// <summary>
        /// إضافة تقييم جديد
        /// </summary>
        Task<CompanyReview> AddReviewAsync(CompanyReview review);

        /// <summary>
        /// تحديث تقييم موجود
        /// </summary>
        Task<CompanyReview> UpdateReviewAsync(CompanyReview review);

        /// <summary>
        /// حذف تقييم
        /// </summary>
        Task<bool> DeleteReviewAsync(int reviewId);

        /// <summary>
        /// الحصول على تقييم بواسطة ID
        /// </summary>
        Task<CompanyReview?> GetReviewByIdAsync(int reviewId);

        /// <summary>
        /// الحصول على متوسط تقييم الشركة
        /// </summary>
        Task<decimal> GetCompanyAverageRatingAsync(int companyId);
    }
}
