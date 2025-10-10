namespace PlatformJobsApi.DTOs.Orders
{

    public class OrderDetailDto
    {
        public int OrderId { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = null!;
        public int CompanyId { get; set; }
        public int UserId { get; set; }
        public string ApplicantFullName { get; set; } = null!;
        public string? ResumePath { get; set; }

        public string? CoverLetter { get; set; }
        public DateTimeOffset SubmittedAt { get; set; }   // ← Offset
        public string OrderStatus { get; set; } = null!;

        public DateTimeOffset? InterviewAt { get; set; }  // جديد
        public string? Note { get; set; }                 // جديد

        public DateTimeOffset? HiredAt { get; set; }      // جديد
        public int? HiredForJobId { get; set; }           // جديد
    }


}
