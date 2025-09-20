namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanyTeamQueryDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public string? SortBy { get; set; } = "JoinedAt"; // FullName | RoleName | JoinedAt ...
        public bool Desc { get; set; } = true;
    }

}
