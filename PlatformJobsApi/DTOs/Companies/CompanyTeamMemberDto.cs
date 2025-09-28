namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanyTeamMemberDto
    {
        public int CompanyUserId { get; set; }
        public int UserId { get; set; }

        // معلومات العضو
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;

        // معلومات الدور
        public int RoleId { get; set; }
        public string RoleName { get; set; } = null!;

        public DateTime JoinedAt { get; set; }

        public string? ProfilePhoto { get; set; }
    }
}
