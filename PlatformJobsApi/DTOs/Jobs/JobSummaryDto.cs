namespace PlatformJobsApi.DTOs.Jobs
{
    public class JobSummaryDto
    {
        public int JobId { get; set; }
        public string Title { get; set; } = null!;
        public string CompanyName { get; set; } = null!;
        public string? LocationCity { get; set; }
        public string JobType { get; set; } = null!;
        public string ExperienceLevel { get; set; } = null!;
        public string JobStatus { get; set; } = null!;
        public DateTime PostedAt { get; set; }
        public decimal? SalaryMin { get; set; }
        public decimal? SalaryMax { get; set; }
        public bool IsRemote { get; set; }

        public int? OrdersCount { get; set; }

        public bool IsSaved { get; set; }
    }

}
