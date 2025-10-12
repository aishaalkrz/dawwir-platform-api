// ICompanyService.cs
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.DTOs.Review;
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Helpers;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface ICompanyService
    {
        Task<CompanyDetailDto?> GetCompanyByIdAsync(int companyId);
        Task<IEnumerable<CompanySummaryDto>> GetCompaniesAsync();

        Task<CompanyDetailDto?> UpdateCompanyAsync(int companyId, UpdateCompanyDto dto, int actorUserId);
        Task<bool> DeleteCompanyAsync(int companyId, int actorUserId);

        Task<bool> ChangeCompanyNameAsync(int companyId, ChangeCompanyNameDto dto, int actorUserId);
        Task<bool> AddCompanyUserAsync(int companyId, AddCompanyUserDto dto, int actorUserId);
        Task<IEnumerable<CompanyTeamMemberDto>?> GetCompanyTeamAsync(int companyId);
        Task<bool> RemoveCompanyUserAsync(int companyId, int companyUserId, int actorUserId);

        Task<PagedResult<CompanyTeamMemberDto>?> GetCompanyTeamPagedAsync(
            int companyId, int pageIndex, int pageSize, string? search, string sortBy, string sortDir);

        Task<int?> GetCompanyTeamCountAsync(int companyId);

        Task<CompanyDetailDto?> UpdateCompanyLogoAsync(int companyId, IFormFile file, int actorUserId);


        Task<bool> UpdateCompanyUserAsync(int companyId, int companyUserId, UpdateCompanyUserRoleDto dto, int actorUserId);
        Task<UserProfileDto?> GetCompanyUserProfileAsync(int companyId, int userId, int actorUserId);



        Task<bool> IsOwnerOfCompanyAsync(int userId, int companyId);
        Task<int[]> GetOwnedCompanyIdsAsync(int userId);

        Task<int?> GetCompanyApplicationsCountAsync(int companyId);



        Task<CompanyListResponse> GetCompaniesAsync(CompanySearchParams searchParams);
        Task<CompanyDetailDto?> GetCompanyDetailsAsync(int companyId);
        Task<ApiResponse<CompanyReviewDto>> AddReviewAsync(int userId, CreateReviewDto reviewDto);
        Task<ApiResponse<CompanyReviewDto>> UpdateReviewAsync(int userId, UpdateReviewDto reviewDto);
        Task<ApiResponse<bool>> DeleteReviewAsync(int userId, int reviewId);
        Task<List<CompanyJobDto>> GetCompanyJobsAsync(int companyId);



        /// <summary>
        /// الحصول على تفاصيل الشركة الكاملة مع التقييمات والوظائف
        /// </summary>
        Task<CompanyDetailDto?> GetCompanyFullDetailsAsync(int companyId);

        /// <summary>
        /// الحصول على وظائف الشركة النشطة
        /// </summary>
        Task<List<CompanyJobDto>> GetCompanyActiveJobsAsync(int companyId);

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
        /// الحصول على تقييم المستخدم للشركة
        /// </summary>
        Task<CompanyReviewDto?> GetUserReviewForCompanyAsync(int userId, int companyId);

        /// <summary>
        /// الحصول على متوسط تقييم الشركة
        /// </summary>
        Task<decimal> GetCompanyAverageRatingAsync(int companyId);



    }
}
