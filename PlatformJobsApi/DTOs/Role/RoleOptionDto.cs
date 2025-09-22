namespace PlatformJobsApi.DTOs.Role
{
    public class RoleOptionDto
    {
        public int Id { get; set; }            // RoleId
        public string Name { get; set; } = ""; // RoleName (انجليزي في الداتابيس)
        public string Scope { get; set; } = "Company";
    }
}
