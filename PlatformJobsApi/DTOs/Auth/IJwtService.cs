using PlatformJobsApi.DTOs.Auth.Login;

namespace PlatformJobsApi.DTOs.Auth
{
    public interface IJwtService
    {
        string GenerateToken(int userId, string email, List<RoleDto> roles);
    }

}
