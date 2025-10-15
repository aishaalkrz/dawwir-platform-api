namespace PlatformJobsApi.DTOs.UserProfile
{
    public class ProfileCompletenessDto
    {
        public int UserId { get; set; }
        public int Percent { get; set; }           // 0..100
        public bool CanApply { get; set; }         // true إذا مكتمل تماماً
        public List<string> Missing { get; set; } = new(); // مفاتيح عناصر ناقصة (للتعريب في الفرونت)
    }
}
