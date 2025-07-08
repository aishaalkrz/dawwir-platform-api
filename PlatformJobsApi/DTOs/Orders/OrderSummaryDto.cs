namespace PlatformJobsApi.DTOs.Orders
{
    public class OrderSummaryDto
    {
        public int OrderId { get; set; }
        public string ApplicantName { get; set; } = null!;
        public string Status { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
