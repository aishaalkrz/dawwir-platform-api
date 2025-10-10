namespace PlatformJobsApi.DTOs.Jobs
{
    public class JobDetailDto
    {
        public int JobId { get; set; }
        public string Title { get; set; } = null!;
        public string CompanyName { get; set; } = null!;
        public int CompanyId { get; set; }
        public string? LocationCity { get; set; }
        public string? LocationState { get; set; }
        public string? LocationCountry { get; set; }
        public string? LanguagesRequired { get; set; }
        public bool IsRemote { get; set; }
        public string JobType { get; set; } = null!;
        public string ExperienceLevel { get; set; } = null!;
        public string EducationLevel { get; set; } = null!;
        public string JobStatus { get; set; } = null!;
        public DateTime PostedAt { get; set; }
        public decimal? SalaryMin { get; set; }
        public decimal? SalaryMax { get; set; }
        public string? Description { get; set; }
        public bool IsOwnerOfCompany { get; set; }
        public DateTime? JobDeadline { get; set; }
        public string? Benefits { get; set; }
        public List<string>? Skills { get; set; }
        public List<string>? Categories { get; set; }
        public bool IsSaved { get; set; }
    }

}
