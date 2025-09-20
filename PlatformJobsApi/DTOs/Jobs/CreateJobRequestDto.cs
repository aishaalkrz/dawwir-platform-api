namespace PlatformJobsApi.DTOs.Jobs
{
    public class CreateJobRequestDto
    {
        public string Title { get; set; } = null!;
        public decimal? SalaryMin { get; set; }
        public decimal? SalaryMax { get; set; }
        public DateTime? JobDeadline { get; set; }
        public string? LanguagesRequired { get; set; }
        public string? LocationCity { get; set; }
        public string? LocationState { get; set; }
        public string? LocationCountry { get; set; }
        public bool IsRemote { get; set; } = false;
        public string ExperienceLevel { get; set; } = "Any"; // Entry, Mid, Senior, Any
        public string? Benefits { get; set; }
        public string Description { get; set; } = null!;
        public string JobType { get; set; } = null!; // Full-Time, Part-Time, etc.
        public string JobStatus { get; set; } = "Open"; // Open, Closed, Draft
        public string EducationLevel { get; set; } = null!; // High School , Bachelor's, Master's, PhD, etc.
        public List<JobSkillInputDto>? Skills { get; set; }
        public List<int>? CategoryId { get; set; } 
    }
}
