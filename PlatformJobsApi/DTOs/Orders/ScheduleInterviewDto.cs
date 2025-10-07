namespace PlatformJobsApi.DTOs.Orders
{
    public class ScheduleInterviewDto
    {
        public DateTimeOffset InterviewAt { get; set; }
        public string? Note { get; set; }
    }
}
