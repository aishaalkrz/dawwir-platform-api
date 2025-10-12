namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanyListResponse
    {
        public List<CompanyListDto> Companies { get; set; }
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
