namespace PlatformJobsApi.DTOs.Jobs
{
    public class UpdateJobStatusDto
    {
        public string JobStatus { get; set; } = null!; // Open, Paused, Closed...
    }
}
