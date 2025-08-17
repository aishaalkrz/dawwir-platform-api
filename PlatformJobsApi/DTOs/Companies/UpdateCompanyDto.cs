namespace PlatformJobsApi.DTOs.Companies
{
    public class UpdateCompanyDto
    {
        public string? Industry { get; set; }
        public string? AddressCity { get; set; }
        public string? AddressState { get; set; }
        public string? AddressCountry { get; set; }

        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Website { get; set; }
        public string? LogoUrl { get; set; }

        // اجعل تعديلها اختياريًا حسب السياسة لديك
        public string? SizeRange { get; set; }
        public int? FoundedYear { get; set; }
        public string? Description { get; set; }
    }
}
