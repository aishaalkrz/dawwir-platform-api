namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanyJobDto
    {
        public int JobId { get; set; }
        public string Title { get; set; }
        public string JobType { get; set; }
        public string ExperienceLevel { get; set; }
        public bool IsRemote { get; set; }

        // الراتب
        public decimal? SalaryMin { get; set; }
        public decimal? SalaryMax { get; set; }
        public string SalaryRange => SalaryMin.HasValue && SalaryMax.HasValue
            ? $"{SalaryMin:N0} - {SalaryMax:N0}"
            : "غير محدد";

        // الموقع
        public string? AddressCity { get; set; }
        public string? AddressState { get; set; }

        // التواريخ
        public DateTime PostedAt { get; set; }
        public DateTime? JobDeadline { get; set; }

        // عدد المتقدمين
        public int ApplicantsCount { get; set; }
    }
}
