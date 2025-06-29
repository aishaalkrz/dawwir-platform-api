namespace PlatformJobsApi.DTOs.Auth
{
    public class RegisterUserRequest
    {
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string NationalNumber { get; set; } = null!;
        public string Password { get; set; } = null!;
    }

}
