using PlatformJobsApi.DTOs.Auth.Forget_Password;
using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.DTOs.Auth.Register;
using PlatformJobsApi.DTOs.Auth.Reset_Password;

namespace PlatformJobsApi.Services.Auth.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request);

        Task<bool> RegisterCompanyWithOwnerAsync(RegisterCompanyRequest request);

        Task<bool> RegisterUserAsync(RegisterUserRequest request);

        Task<bool> ForgotPasswordAsync(ForgotPasswordRequest request);

        
        Task<bool> ResetPasswordAsync(ResetPasswordRequest request);


        Task<bool> DeactivateMyAccountAsync(int currentUserId, string? reason = null);
        Task<bool> ReactivateMyAccountAsync(int currentUserId);
        Task<bool> DeleteMyAccountAsync(int currentUserId, string? reason = null);

    }
}
