namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanyReviewDto
    {
        public int ReviewId { get; set; }
        public int Rating { get; set; }
        public string ReviewText { get; set; }
        public DateTime CreatedAt { get; set; }

        // معلومات المراجع
        public int UserId { get; set; }
        public string UserFullName { get; set; }
        public string UserProfilePhoto { get; set; }

        // وقت نسبي (منذ 3 أيام، منذ أسبوع، إلخ)
        public string TimeAgo
        {
            get
            {
                var timeSpan = DateTime.UtcNow - CreatedAt;

                if (timeSpan.TotalDays < 1)
                    return timeSpan.TotalHours < 1
                        ? $"منذ {(int)timeSpan.TotalMinutes} دقيقة"
                        : $"منذ {(int)timeSpan.TotalHours} ساعة";

                if (timeSpan.TotalDays < 7)
                    return $"منذ {(int)timeSpan.TotalDays} يوم";

                if (timeSpan.TotalDays < 30)
                    return $"منذ {(int)(timeSpan.TotalDays / 7)} أسبوع";

                if (timeSpan.TotalDays < 365)
                    return $"منذ {(int)(timeSpan.TotalDays / 30)} شهر";

                return $"منذ {(int)(timeSpan.TotalDays / 365)} سنة";
            }
        }
    }
}
