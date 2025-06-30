namespace PlatformJobsApi.DTOs.Auth.Login
{
    public class RoleDto
    {
        public string RoleName { get; set; } = null!;
        public string RoleScope { get; set; } = null!;
        public int? CompanyId { get; set; }  // null في حال كانت صلاحية نظام
    }
}
