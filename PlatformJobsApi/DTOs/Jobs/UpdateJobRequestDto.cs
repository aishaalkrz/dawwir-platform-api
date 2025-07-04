namespace PlatformJobsApi.DTOs.Jobs
{
    public class UpdateJobRequestDto : CreateJobRequestDto
    {
        public int JobId { get; set; }
    }
}
