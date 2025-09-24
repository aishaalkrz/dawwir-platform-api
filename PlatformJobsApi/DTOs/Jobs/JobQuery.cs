namespace PlatformJobsApi.DTOs.Jobs
{
    public class JobQuery
    {
        public string? Search { get; set; }
        public string? Status { get; set; }   // Open | Paused | Closed
        public string? Type { get; set; }     // Full-time | Part-time | Contract ...
        public string? Level { get; set; }    // Junior | Mid | Senior ...
        public string? City { get; set; }
        public bool? IsRemote { get; set; }
        public string? Sort { get; set; }     // newest|oldest|salaryDesc|salaryAsc
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public bool IncludeOrdersCount { get; set; } = false;
    }
}
