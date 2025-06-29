using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class UserProfile
{
    public int ProfileId { get; set; }

    public int UserId { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public string? Bio { get; set; }

    public string? LinkedinUrl { get; set; }

    public string? GithubUrl { get; set; }

    public string? ProfilePhoto { get; set; }

    public string? AddressCity { get; set; }

    public string? AddressState { get; set; }

    public string? AddressCountry { get; set; }

    public string EmploymentStatus { get; set; } = null!;

    public string? EducationLevel { get; set; }

    public string? EducationField { get; set; }

    public string? ResumePath { get; set; }

    public DateTime? ResumeUploadedAt { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public decimal? SalaryMin { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
