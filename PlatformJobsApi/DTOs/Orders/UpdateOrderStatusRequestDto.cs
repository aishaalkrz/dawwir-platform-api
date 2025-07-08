namespace PlatformJobsApi.DTOs.Orders
{
    public class UpdateOrderStatusRequestDto
    {
        public int OrderId { get; set; }
        public string NewStatus { get; set; } = null!; // e.g., "Approved", "Rejected"
    }
}
