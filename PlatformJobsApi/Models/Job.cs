using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class Job
{
    public int JobId { get; set; }

    public int CompanyId { get; set; }

    public string Title { get; set; } = null!;

    public decimal? SalaryMin { get; set; }

    public decimal? SalaryMax { get; set; }

    public DateTime PostedAt { get; set; }

    public DateTime? JobDeadline { get; set; }

    public string? LanguagesRequired { get; set; }

    public string? LocationCity { get; set; }

    public string? LocationState { get; set; }

    public string? LocationCountry { get; set; }

    public bool IsRemote { get; set; }

    public string ExperienceLevel { get; set; } = null!;

    public string? Benefits { get; set; }

    public string? Description { get; set; }

    public string JobType { get; set; } = null!;

    public string JobStatus { get; set; } = null!;

    public string EducationLevel { get; set; } = null!;

    public virtual Company Company { get; set; } = null!;

    public virtual ICollection<JobSkill> JobSkills { get; set; } = new List<JobSkill>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<JobCategory> Categories { get; set; } = new List<JobCategory>();

    public virtual ICollection<UserSavedJob> SavedByUsers { get; set; } = new List<UserSavedJob>();
}
