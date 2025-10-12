namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanyRatingStatsDto
    {
        public decimal AverageRating { get; set; } // متوسط التقييم الكلي
        public int TotalReviews { get; set; } // إجمالي عدد المراجعات

        // توزيع التقييمات (كم شخص أعطى 5 نجوم، 4 نجوم، إلخ)
        public int FiveStarsCount { get; set; }
        public int FourStarsCount { get; set; }
        public int ThreeStarsCount { get; set; }
        public int TwoStarsCount { get; set; }
        public int OneStarCount { get; set; }

        // النسب المئوية
        public decimal FiveStarsPercentage => TotalReviews > 0 ? (FiveStarsCount * 100m / TotalReviews) : 0;
        public decimal FourStarsPercentage => TotalReviews > 0 ? (FourStarsCount * 100m / TotalReviews) : 0;
        public decimal ThreeStarsPercentage => TotalReviews > 0 ? (ThreeStarsCount * 100m / TotalReviews) : 0;
        public decimal TwoStarsPercentage => TotalReviews > 0 ? (TwoStarsCount * 100m / TotalReviews) : 0;
        public decimal OneStarPercentage => TotalReviews > 0 ? (OneStarCount * 100m / TotalReviews) : 0;
    }
}
