using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class Company
{
    public int CompanyId { get; set; }

    public string CompanyName { get; set; } = null!;

    public string? Industry { get; set; }

    public string? AddressCity { get; set; }

    public string? AddressState { get; set; }

    public string? AddressCountry { get; set; }

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string? Website { get; set; }

    public string? LogoUrl { get; set; }

    public string SizeRange { get; set; } = null!;

    public int? FoundedYear { get; set; }

    public string? Description { get; set; }
    public string CompanyStatus { get; set; }

    public virtual ICollection<CompanyReview> CompanyReviews { get; set; } = new List<CompanyReview>();

    public virtual ICollection<CompanyUser> CompanyUsers { get; set; } = new List<CompanyUser>();

    public virtual ICollection<Job> Jobs { get; set; } = new List<Job>();
}
