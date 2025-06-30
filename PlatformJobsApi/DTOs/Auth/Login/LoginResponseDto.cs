namespace PlatformJobsApi.DTOs.Auth.Login
{
    public class LoginResponseDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Token { get; set; } = null!;
        public List<RoleDto> Roles { get; set; } = new();
    }
}
