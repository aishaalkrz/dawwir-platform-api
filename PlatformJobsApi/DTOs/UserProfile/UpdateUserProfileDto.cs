namespace PlatformJobsApi.DTOs.UserProfile
{
    public class UpdateUserProfileDto
    {
        public string? Gender { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? Bio { get; set; }
        public string? LinkedInUrl { get; set; }
        public string? GitHubUrl { get; set; }
        public string? AddressCity { get; set; }
        public string? AddressState { get; set; }
        public string? AddressCountry { get; set; }
        public string? EmploymentStatus { get; set; }
        public string? EducationLevel { get; set; }
        public string? EducationField { get; set; }
        public decimal? SalaryMin { get; set; }
    }
}
