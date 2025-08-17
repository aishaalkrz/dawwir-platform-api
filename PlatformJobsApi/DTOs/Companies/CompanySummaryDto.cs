namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanySummaryDto
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = null!;
        public string? Industry { get; set; }
        public string? AddressCity { get; set; }
        public string? AddressCountry { get; set; }
        public string? LogoUrl { get; set; }
        public string SizeRange { get; set; } = null!;
    }
}
