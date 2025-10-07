using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface IPasswordResetTokenRepository
    {
        Task<PasswordResetToken?> GetByTokenAsync(string token);
        Task AddAsync(PasswordResetToken token);

        Task UpdateAsync(PasswordResetToken token);
        Task DeleteAsync(PasswordResetToken token);

        Task InvalidateActiveTokensForUserAsync(int userId);


    }

}
