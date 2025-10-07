namespace PlatformJobsApi.Models
{
    public class UserSavedJob
    {
        public int UserId { get; set; }
        public int JobId { get; set; }
        public DateTime SavedAt { get; set; } = DateTime.UtcNow;

        public virtual User User { get; set; } = null!;
        public virtual Job Job { get; set; } = null!;
    }
}
