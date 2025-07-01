using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.DTOs.Auth.Register;

namespace PlatformJobsApi.Services.Auth.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request);

        Task<bool> RegisterCompanyWithOwnerAsync(RegisterCompanyRequest request);

        Task<bool> RegisterUserAsync(RegisterUserRequest request);

    }
}
