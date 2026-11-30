using PlatformJobsApi.DTOs.Admin;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IAdminUserRepository
    {
        Task<PagedResult<AdminUserListItemDto>> GetUsersAsync(AdminUserListRequest req, CancellationToken ct);
        Task<AdminUserDetailDto?> GetUserAsync(int userId, CancellationToken ct);
        Task<bool> ActivateAsync(int userId, CancellationToken ct, int? actorUserId = null);
        Task<bool> DeactivateAsync(int userId, string? reason, CancellationToken ct, int? actorUserId = null);
        Task<bool> HardDeleteAsync(int userId, CancellationToken ct, int? actorUserId = null);
    }
}
