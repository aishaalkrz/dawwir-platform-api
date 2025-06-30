using PlatformJobsApi.DTOs.Auth;
using PlatformJobsApi.DTOs.Auth.Login;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request);

        Task<bool> RegisterCompanyWithOwnerAsync(RegisterCompanyRequest request);

        Task<bool> RegisterUserAsync(RegisterUserRequest request);

    }
}
