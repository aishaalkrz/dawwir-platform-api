namespace PlatformJobsApi.DTOs.UserProfile
{
    public class UserProfileDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Gender { get; set; }
        public DateOnly? DateOfBirth { get; set; }

        public string? Bio { get; set; }
        public string? LinkedInUrl { get; set; }
        public string? GitHubUrl { get; set; }
        public string? ProfilePhoto { get; set; }

        public string? AddressCity { get; set; }
        public string? AddressState { get; set; }
        public string? AddressCountry { get; set; }

        public string EmploymentStatus { get; set; } = null!;
        public string? EducationLevel { get; set; }
        public string? EducationField { get; set; }

        public string? ResumePath { get; set; }
        public DateTime? ResumeUploadedAt { get; set; }

        public decimal? SalaryMin { get; set; }

        public List<UserSkillDto> Skills { get; set; } = new();
        public List<string> Languages { get; set; } = new();
    }
}
