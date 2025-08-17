namespace PlatformJobsApi.DTOs.Companies
{
    public class CreateCompanyRequestDto
    {
        public string CompanyName { get; set; } = null!;
        public string? Industry { get; set; }
        public string? AddressCity { get; set; }
        public string? AddressState { get; set; }
        public string? AddressCountry { get; set; }

        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public string? Website { get; set; }
        public string? LogoUrl { get; set; }

        // must match DB constraint
        public string SizeRange { get; set; } = null!; // '1-10','11-50','51-200','201-500','501-1000','1000+','10000+'
        public int? FoundedYear { get; set; }
        public string? Description { get; set; }
    }
}
