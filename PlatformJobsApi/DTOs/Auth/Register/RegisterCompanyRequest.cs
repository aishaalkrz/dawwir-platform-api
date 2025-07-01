namespace PlatformJobsApi.DTOs.Auth.Register
{
    public class RegisterCompanyRequest
    {
        // بيانات المستخدم
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string NationalNumber { get; set; } = null!;
        public string Password { get; set; } = null!;

        // بيانات الشركة
        public string CompanyName { get; set; } = null!;
        public string Industry { get; set; } = null!;
        public string City { get; set; } = null!;
        public string State { get; set; } = null!;
        public string Country { get; set; } = null!;
        public string Website { get; set; } = null!;
        public string SizeRange { get; set; } = null!;

    }
}
