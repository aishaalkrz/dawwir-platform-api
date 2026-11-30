using PlatformJobsApi.DTOs.Auth.Login;

namespace PlatformJobsApi.Services.Auth.Interfaces
{
    public interface IJwtService
    {
        string GenerateToken(int userId, string email, List<RoleDto> roles, Guid securityStamp);
    }

}
