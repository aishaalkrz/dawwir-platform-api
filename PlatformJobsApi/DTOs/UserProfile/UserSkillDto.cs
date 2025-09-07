namespace PlatformJobsApi.DTOs.UserProfile
{
    public class UserSkillDto
    {
        public int SkillId { get; set; }
        public string SkillName { get; set; } = null!;
        public int Proficiency { get; set; }
        public int YearsExperience { get; set; }
    }
}
