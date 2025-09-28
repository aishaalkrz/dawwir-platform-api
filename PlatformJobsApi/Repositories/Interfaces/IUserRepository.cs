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
        Task UpdateAsync(User user);

        Task<User?> GetByIdAsync(int userId);
        Task<UserProfileDto?> GetUserProfileDtoAsync(int userId);

    }
}
