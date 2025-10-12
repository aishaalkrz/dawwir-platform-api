namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanyDetailDto
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = null!;
        public string? Industry { get; set; }

        public string? AddressCity { get; set; }
        public string? AddressState { get; set; }
        public string? AddressCountry { get; set; }

        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public string? Website { get; set; }
        public string? LogoUrl { get; set; }

        public string SizeRange { get; set; } = null!;
        public int? FoundedYear { get; set; }
        public string? Description { get; set; }

        // معلومات إضافية مفيدة للعرض
        public int JobsCount { get; set; }
        public int TeamCount { get; set; }
        public double? AvgRating { get; set; }  // إن أردت حسابه لاحقًا من CompanyReviews


        // إحصائيات التقييم التفصيلية
        public CompanyRatingStatsDto RatingStats { get; set; }

        // المراجعات
        public List<CompanyReviewDto> Reviews { get; set; }

        // الوظائف النشطة
        public List<CompanyJobDto> ActiveJobs { get; set; }
    }
}
