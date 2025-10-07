namespace PlatformJobsApi.DTOs.Orders
{
    public class UpdateOrderStatusRequestDto
    {
        public string OrderStatus { get; set; } = null!;
        public DateTimeOffset? InterviewAt { get; set; }  // ← Offset ليتطابق مع الكيان
        public string? Note { get; set; }
    }

}
