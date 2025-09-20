namespace PlatformJobsApi.DTOs.Companies
{
    public class AddCompanyUserDto
    {
        
        public string? Email { get; set; }
        public int? UserId { get; set; }
        public int RoleId { get; set; }
    }
}
