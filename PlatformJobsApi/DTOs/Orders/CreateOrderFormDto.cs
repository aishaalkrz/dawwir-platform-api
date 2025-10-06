namespace PlatformJobsApi.DTOs.Orders
{
    public class CreateOrderFormDto
    {
        public int JobId { get; set; }

        // أحد الخيارين: إمّا رفع ملف، أو تمرير مسار جاهز (سابقًا)
        public IFormFile? Resume { get; set; }

        public string? ResumePath { get; set; }

        public string? CoverLetter { get; set; }
    }
}
