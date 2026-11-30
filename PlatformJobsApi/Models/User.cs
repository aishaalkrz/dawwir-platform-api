using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class User
{
    public int UserId { get; set; }

    public string NationalNumber { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public Guid SecurityStamp { get; set; } = Guid.NewGuid();

    public string PasswordHash { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public string NationalStatus { get; set; } = null!;

    public bool IsActive { get; set; }
    public DateTime? DeactivatedAt { get; set; }
    public string? DeactivateReason { get; set; }


    public virtual ICollection<CompanyReview> CompanyReviews { get; set; } = new List<CompanyReview>();

    public virtual ICollection<CompanyUser> CompanyUsers { get; set; } = new List<CompanyUser>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<UserLanguage> UserLanguages { get; set; } = new List<UserLanguage>();

    public virtual UserProfile? UserProfile { get; set; }

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

    public virtual ICollection<UserSkill> UserSkills { get; set; } = new List<UserSkill>();

    public virtual ICollection<UsersAudit> UsersAudits { get; set; } = new List<UsersAudit>();
    public virtual ICollection<UserSavedJob> SavedJobs { get; set; } = new List<UserSavedJob>();

}
