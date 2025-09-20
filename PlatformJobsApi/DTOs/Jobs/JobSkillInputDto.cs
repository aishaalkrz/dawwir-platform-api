namespace PlatformJobsApi.DTOs.Jobs
{
    public class JobSkillInputDto
    {
        public int SkillId { get; set; }
        public int RequiredProficiency { get; set; } = 60;
        public bool IsMandatory { get; set; } = false;
    }
}
