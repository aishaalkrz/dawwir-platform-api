using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email);
        Task<bool> EmailExistsAsync(string email);
        Task<bool> NationalNumberExistsAsync(string nationalNumber);
        Task AddAsync(User user);
        Task<bool> DeactivateAsync(int userId, int? actorUserId = null, string? ip = null, string? sessionId = null);

        // (اختياري) حذف فعلي
        Task HardDeleteAsync(int userId, int? actorUserId = null, string? reason = null);
        Task UpdateAsync(User user);

        Task<User?> GetByIdAsync(int userId);
        Task<UserProfileDto?> GetUserProfileDtoAsync(int userId);

        Task AddAuditAsync(UsersAudit audit);

    }
}
