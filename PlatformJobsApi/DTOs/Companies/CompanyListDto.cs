namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanyListDto
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }
        public string Industry { get; set; }

        // الموقع
        public string? AddressCity { get; set; }
        public string? AddressState { get; set; }
        public string? AddressCountry { get; set; }

        // معلومات إضافية
        public string LogoUrl { get; set; }
        public string SizeRange { get; set; }
        public int? FoundedYear { get; set; }

        // إحصائيات التقييم
        public decimal AverageRating { get; set; }
        public int TotalReviews { get; set; } // عدد المراجعات

        // إحصائيات الوظائف
        public int ActiveJobsCount { get; set; } // عدد الوظائف النشطة

        // موقع مختصر للعرض
    }
}
