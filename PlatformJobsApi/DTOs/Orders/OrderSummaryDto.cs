namespace PlatformJobsApi.DTOs.Orders
{
    public class OrderSummaryDto
    {
        public int OrderId { get; set; }
        public int JobId { get; set; }         
        public int UserId { get; set; }         
        public string? ResumePath { get; set; }
        public string JobTitle { get; set; } = null!;
        public string ApplicantFullName { get; set; } = null!;
        public DateTime SubmittedAt { get; set; }
        public string OrderStatus { get; set; } = null!;
    }
}
