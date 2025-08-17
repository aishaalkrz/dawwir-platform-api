namespace PlatformJobsApi.DTOs.Companies
{
    public class AddCompanyUserDto
    {
        public int UserId { get; set; }   // العضو المراد إضافته
        public int RoleId { get; set; }   // يجب أن يكون دور Company-scope: HR أو Recruiter
    }
}
