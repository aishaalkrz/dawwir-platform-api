namespace PlatformJobsApi.DTOs.Orders
{
    public class OrderDetailDto
    {
        public int OrderId { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = null!;
        public int UserId { get; set; }
        public string ApplicantFullName { get; set; } = null!;
        public string? ResumePath { get; set; }
        public DateTime SubmittedAt { get; set; }
        public string OrderStatus { get; set; } = null!;
    }

}
