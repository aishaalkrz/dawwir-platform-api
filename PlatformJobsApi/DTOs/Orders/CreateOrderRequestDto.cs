namespace PlatformJobsApi.DTOs.Orders
{
    public class CreateOrderRequestDto
    {
        public int JobId { get; set; }
        public string? CoverLetter { get; set; }
    }
}
