using System.ComponentModel.DataAnnotations;
using PlatformJobsApi.Helpers.Validation;
namespace PlatformJobsApi.DTOs.Companies
{
    public class CreateCompanyRequestDto
    {
        [Required(ErrorMessage = "CompanyName is required.")]
        [MaxLength(150, ErrorMessage = "CompanyName must be 150 characters or fewer.")]
        public string CompanyName { get; set; } = null!;
        public string? Industry { get; set; }

        [MaxLength(100)]
        public string? AddressCity { get; set; }
        [MaxLength(100)]
        public string? AddressState { get; set; }
        [MaxLength(100)]
        public string? AddressCountry { get; set; }

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Email format is invalid.")]
        [MaxLength(200)]
        public string Email { get; set; } = null!;

        // must match DB constraint
        [Required(ErrorMessage = "SizeRange is required.")]
        [AllowedSizeRange]
        public string SizeRange { get; set; } = null!; // '1-10','11-50','51-200','201-500','501-1000','1000+','10000+'

    }
}
