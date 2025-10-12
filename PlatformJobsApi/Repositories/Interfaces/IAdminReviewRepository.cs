using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Repositories.Interfaces
{

    public interface IAdminReviewRepository
    {
        Task<PagedResult<AdminReviewListItemDto>> GetReviewsAsync(AdminReviewListRequest req, CancellationToken ct);
    }
}
