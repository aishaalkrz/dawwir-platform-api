namespace PlatformJobsApi.DTOs.Jobs
{
    public class JobSearchDto
    {
        public string? Keyword { get; set; }
        public string? City { get; set; }
        public string? JobType { get; set; }
        public decimal? MinSalary { get; set; }
        public bool? IsRemote { get; set; }
    }
}
