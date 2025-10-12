using System.ComponentModel.DataAnnotations;

namespace PlatformJobsApi.DTOs.Companies
{
    public class CompanySearchParams
    {
        public string? SearchTerm { get; set; }
        public string? Industry { get; set; }
        public string? AddressCity { get; set; }
        public string? SizeRange { get; set; }
        public string? SortBy { get; set; }
        public bool? IsDescending { get; set; }

        [Range(1, int.MaxValue)]
        public int PageNumber { get; set; } = 1;

        [Range(1, 100)]
        public int PageSize { get; set; } = 12;
    }
}
