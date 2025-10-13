using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Data;

public partial class PlatformJobsContext : DbContext
{
    public PlatformJobsContext()
    {
    }

    public PlatformJobsContext(DbContextOptions<PlatformJobsContext> options)
        : base(options)
    {
    }


    public DbSet<PasswordResetToken> PasswordResetTokens { get; set; } = null!;

    public virtual DbSet<Company> Companies { get; set; }

    public virtual DbSet<UserSavedJob> UserSavedJobs { get; set; }

    public virtual DbSet<CompanyReview> CompanyReviews { get; set; }

    public virtual DbSet<CompanyUser> CompanyUsers { get; set; }

    public virtual DbSet<Job> Jobs { get; set; }

    public virtual DbSet<JobCategory> JobCategories { get; set; }

    public virtual DbSet<JobSkill> JobSkills { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Skill> Skills { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserLanguage> UserLanguages { get; set; }

    public virtual DbSet<UserProfile> UserProfiles { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    public virtual DbSet<UserSkill> UserSkills { get; set; }

    public virtual DbSet<UsersAudit> UsersAudits { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Data Source=DESKTOP-AISHA\\SQLEXPRESS; Initial Catalog=platformJobs;Integrated Security=True;Encrypt=True;Trust Server Certificate=True");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.CompanyId).HasName("PK__Companie__3E26723598AE5BA3");

            entity.HasIndex(e => e.CompanyName, "UQ__Companie__6D1B87CB6C19B83F").IsUnique();

            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.AddressCity)
                .HasMaxLength(100)
                .HasColumnName("address_city");
            entity.Property(e => e.AddressCountry)
                .HasMaxLength(100)
                .HasColumnName("address_country");
            entity.Property(e => e.AddressState)
                .HasMaxLength(100)
                .HasColumnName("address_state");
            entity.Property(e => e.CompanyName)
                .HasMaxLength(255)
                .HasColumnName("company_name");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .HasColumnName("email");
            entity.Property(e => e.FoundedYear).HasColumnName("founded_year");
            entity.Property(e => e.Industry)
                .HasMaxLength(255)
                .HasColumnName("industry");
            entity.Property(e => e.LogoUrl)
                .HasMaxLength(500)
                .HasColumnName("logo_url");
            entity.Property(e => e.Phone)
                .HasMaxLength(50)
                .HasColumnName("phone");
            entity.Property(e => e.SizeRange)
                .HasMaxLength(100)
                .HasColumnName("size_range");
            entity.Property(e => e.Website)
                .HasMaxLength(255)
                .HasColumnName("website");


            entity.Property(x => x.CompanyStatus)
                .HasColumnName("company_status")
                  .HasDefaultValue("Active")
                .HasMaxLength(30);

            entity.HasIndex(x => new { x.CompanyStatus, x.CompanyName })
             .HasDatabaseName("IX_Companies_Status_Name");
        });

        modelBuilder.Entity<CompanyReview>(entity =>
        {
            entity.HasKey(e => e.ReviewId).HasName("PK__CompanyR__60883D9067737210");

            entity.Property(e => e.ReviewId).HasColumnName("review_id");
            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.Rating).HasColumnName("rating");
            entity.Property(e => e.ReviewText).HasColumnName("review_text");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Company).WithMany(p => p.CompanyReviews)
                .HasForeignKey(d => d.CompanyId)
                .HasConstraintName("FK__CompanyRe__compa__4D94879B");

            entity.HasOne(d => d.User).WithMany(p => p.CompanyReviews)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__CompanyRe__user___4E88ABD4");
        });

        modelBuilder.Entity<CompanyUser>(entity =>
        {
            entity.HasKey(e => e.CompanyUserId).HasName("PK__CompanyU__561DCB510C54986D");

            entity.Property(e => e.CompanyUserId).HasColumnName("company_user_id");
            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Company).WithMany(p => p.CompanyUsers)
                .HasForeignKey(d => d.CompanyId)
                .HasConstraintName("FK_CompanyUsers_Companies");

            entity.HasOne(d => d.Role).WithMany(p => p.CompanyUsers)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompanyUsers_Roles");

            entity.HasOne(d => d.User).WithMany(p => p.CompanyUsers)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_CompanyUsers_Users");
        });

        modelBuilder.Entity<Job>(entity =>
        {
            entity.HasKey(e => e.JobId).HasName("PK__Jobs__6E32B6A5B91AB466");

            entity.HasAlternateKey(e => new { e.JobId, e.CompanyId })
             .HasName("AK_Jobs_JobId_CompanyId");

            entity.Property(e => e.JobId).HasColumnName("job_id");
            entity.Property(e => e.Benefits).HasColumnName("benefits");
            entity.Property(e => e.CompanyId).HasColumnName("company_id");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.EducationLevel)
                .HasMaxLength(50)
                .HasColumnName("education_level");
            entity.Property(e => e.ExperienceLevel)
                .HasMaxLength(50)
                .HasDefaultValue("Any")
                .HasColumnName("experience_level");
            entity.Property(e => e.IsRemote).HasColumnName("is_remote");
            entity.Property(e => e.JobDeadline).HasColumnName("job_deadline");
            entity.Property(e => e.JobStatus)
                .HasMaxLength(50)
                .HasColumnName("job_status");
            entity.Property(e => e.JobType)
                .HasMaxLength(50)
                .HasColumnName("job_type");
            entity.Property(e => e.LanguagesRequired)
                .HasMaxLength(255)
                .HasColumnName("languages_required");
            entity.Property(e => e.LocationCity)
                .HasMaxLength(100)
                .HasColumnName("location_city");
            entity.Property(e => e.LocationCountry)
                .HasMaxLength(100)
                .HasColumnName("location_country");
            entity.Property(e => e.LocationState)
                .HasMaxLength(100)
                .HasColumnName("location_state");
            entity.Property(e => e.PostedAt)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("posted_at");
            entity.Property(e => e.SalaryMax)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("salary_max");
            entity.Property(e => e.SalaryMin)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("salary_min");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");

            entity.HasOne(d => d.Company).WithMany(p => p.Jobs)
                .HasForeignKey(d => d.CompanyId)
                .HasConstraintName("FK__Jobs__company_id__619B8048");

            entity.HasMany(d => d.Categories).WithMany(p => p.Jobs)
                .UsingEntity<Dictionary<string, object>>(
                    "JobJobCategory",
                    r => r.HasOne<JobCategory>().WithMany()
                        .HasForeignKey("CategoryId")
                        .HasConstraintName("FK__JobJobCat__categ__68487DD7"),
                    l => l.HasOne<Job>().WithMany()
                        .HasForeignKey("JobId")
                        .HasConstraintName("FK__JobJobCat__job_i__6754599E"),
                    j =>
                    {
                        j.HasKey("JobId", "CategoryId").HasName("PK__JobJobCa__3366583E4ECFF396");
                        j.ToTable("JobJobCategories");
                        j.IndexerProperty<int>("JobId").HasColumnName("job_id");
                        j.IndexerProperty<int>("CategoryId").HasColumnName("category_id");
                    });

            entity.HasIndex(e => new { e.JobStatus, e.PostedAt })
                 .HasDatabaseName("IX_Jobs_Status_PostedAt");

        });

        modelBuilder.Entity<JobCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("PK__JobCateg__D54EE9B41198C8E7");

            entity.HasIndex(e => e.CategoryName, "UQ__JobCateg__5189E255EC404D0B").IsUnique();

            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.CategoryName)
                .HasMaxLength(100)
                .HasColumnName("category_name");
        });

        modelBuilder.Entity<JobSkill>(entity =>
        {
            entity.HasKey(e => new { e.JobId, e.SkillId }).HasName("PK__JobSkill__E1891E9273656A57");

            entity.Property(e => e.JobId).HasColumnName("job_id");
            entity.Property(e => e.SkillId).HasColumnName("skill_id");
            entity.Property(e => e.IsMandatory).HasColumnName("is_mandatory");
            entity.Property(e => e.RequiredProficiency).HasColumnName("required_proficiency");

            entity.HasOne(d => d.Job).WithMany(p => p.JobSkills)
                .HasForeignKey(d => d.JobId)
                .HasConstraintName("FK__JobSkills__job_i__00200768");

            entity.HasOne(d => d.Skill).WithMany(p => p.JobSkills)
                .HasForeignKey(d => d.SkillId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__JobSkills__skill__01142BA1");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotificationId).HasName("PK__Notifica__E059842F6A70F694");

            entity.Property(e => e.NotificationId).HasColumnName("notification_id");
            entity.Property(e => e.IsRead).HasColumnName("is_read");
            entity.Property(e => e.Message).HasColumnName("message");
            entity.Property(e => e.NotificationType)
                .HasMaxLength(50)
                .HasColumnName("notification_type");
            entity.Property(e => e.SentAt)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("sent_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Notificat__user___08B54D69");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("PK_Orders");

            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.JobId).HasColumnName("job_id");
            entity.Property(e => e.CompanyId).HasColumnName("company_id"); // جديد
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.ResumePath).HasMaxLength(500).HasColumnName("resume_path");
            entity.Property(e => e.SubmittedAt).HasDefaultValueSql("(sysutcdatetime())").HasColumnName("submitted_at");
            entity.Property(e => e.OrderStatus).HasMaxLength(50).HasColumnName("order_status");

            // الحقول الجديدة
            entity.Property(e => e.InterviewAt).HasColumnName("interview_at");
            entity.Property(e => e.Note).HasMaxLength(1000).HasColumnName("note");
            entity.Property(e => e.HiredAt).HasColumnName("hired_at");
            entity.Property(e => e.HiredForJobId).HasColumnName("hired_for_job_id");
            entity.Property(o => o.CoverLetter).HasMaxLength(1000).IsUnicode().IsRequired(false);

            // FK مركّب إلى Jobs (يضمن CompanyId مطابق لشركة الـ Job)
            entity.HasOne(o => o.Job)
                  .WithMany(j => j.Orders)
                  .HasForeignKey(o => new { o.JobId, o.CompanyId })
                  .HasPrincipalKey(nameof(Job.JobId), nameof(Job.CompanyId)) 
                  .HasConstraintName("FK_Orders_Jobs_JobId_CompanyId")
                  .OnDelete(DeleteBehavior.Cascade);


            entity.HasOne(o => o.User)
                  .WithMany(u => u.Orders)
                  .HasForeignKey(o => o.UserId)
                  .HasConstraintName("FK_Orders_Users_UserId");

     
            // فهارس
            entity.HasIndex(e => e.CompanyId).HasDatabaseName("IX_Orders_CompanyId");
            entity.HasIndex(e => new { e.UserId, e.JobId })
                  .IsUnique()
                  .HasDatabaseName("UX_Orders_User_Job");

            entity.HasOne(o => o.HiredForJob)
                  .WithMany() // ما عندك collection مقابلة
                  .HasForeignKey(o => o.HiredForJobId)
                  .HasConstraintName("FK_Orders_HiredForJob")
                  .OnDelete(DeleteBehavior.Restrict);


            entity.HasIndex(e => new { e.OrderStatus, e.SubmittedAt })
               .HasDatabaseName("IX_Orders_Status_Submitted");

        });


        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK__Roles__760965CC450EC046");

            entity.HasIndex(e => e.RoleName, "UQ__Roles__783254B1FE68CB11").IsUnique();

            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.RoleName)
                .HasMaxLength(100)
                .HasColumnName("role_name");
            entity.Property(e => e.RoleScope)
                .HasMaxLength(50)
                .HasColumnName("role_scope");
        });

        modelBuilder.Entity<Skill>(entity =>
        {
            entity.HasKey(e => e.SkillId).HasName("PK__Skills__FBBA8379F8B0D0D4");

            entity.HasIndex(e => e.SkillName, "UQ__Skills__73C038ADFB09AE79").IsUnique();

            entity.Property(e => e.SkillId).HasColumnName("skill_id");
            entity.Property(e => e.SkillName)
                .HasMaxLength(255)
                .HasColumnName("skill_name");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__B9BE370FA4498350");

            entity.HasIndex(e => e.NationalNumber, "UQ__Users__4449273AE9CFE598").IsUnique();

            entity.HasIndex(e => e.Email, "UQ__Users__AB6E61645DBEE2AF").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .HasColumnName("email");
            entity.Property(e => e.FullName)
                .HasMaxLength(255)
                .HasColumnName("full_name");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.NationalNumber)
                .HasMaxLength(20)
                .HasColumnName("national_number");
            entity.Property(e => e.NationalStatus)
                .HasMaxLength(50)
                .HasDefaultValue("Not Required")
                .HasColumnName("national_status");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("password_hash");
            

            entity.Property(e => e.DeactivatedAt)
      .HasColumnName("deactivated_at");

            entity.Property(e => e.DeactivateReason)
                  .HasMaxLength(200)
                  .HasColumnName("deactivate_reason");

            entity.HasIndex(e => new { e.IsActive, e.DeactivatedAt })
                  .HasDatabaseName("IX_Users_IsActive_DeactivatedAt");

        


        });

        modelBuilder.Entity<UserLanguage>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.Language }).HasName("PK__UserLang__2744ED5242FCC231");

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.Language)
                .HasMaxLength(100)
                .HasColumnName("language");

            entity.HasOne(d => d.User).WithMany(p => p.UserLanguages)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__UserLangu__user___03F0984C");
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(e => e.ProfileId).HasName("PK__UserProf__AEBB701FDB4B6A55");

            entity.HasIndex(e => e.UserId, "UQ__UserProf__B9BE370EE5E6F1B9").IsUnique();

            entity.Property(e => e.ProfileId).HasColumnName("profile_id");
            entity.Property(e => e.AddressCity)
                .HasMaxLength(100)
                .HasColumnName("address_city");
            entity.Property(e => e.AddressCountry)
                .HasMaxLength(100)
                .HasColumnName("address_country");
            entity.Property(e => e.AddressState)
                .HasMaxLength(100)
                .HasColumnName("address_state");
            entity.Property(e => e.Bio).HasColumnName("bio");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.DateOfBirth).HasColumnName("date_of_birth");
            entity.Property(e => e.EducationField)
                .HasMaxLength(255)
                .HasColumnName("education_field");
            entity.Property(e => e.EducationLevel)
                .HasMaxLength(100)
                .HasColumnName("education_level");
            entity.Property(e => e.EmploymentStatus)
                .HasMaxLength(50)
                .HasDefaultValue("Not Set")
                .HasColumnName("employment_status");
            entity.Property(e => e.Gender)
                .HasMaxLength(20)
                .HasColumnName("gender");
            entity.Property(e => e.GithubUrl)
                .HasMaxLength(255)
                .HasColumnName("github_url");
            entity.Property(e => e.Latitude).HasColumnName("latitude");
            entity.Property(e => e.LinkedinUrl)
                .HasMaxLength(255)
                .HasColumnName("linkedin_url");
            entity.Property(e => e.Longitude).HasColumnName("longitude");
            entity.Property(e => e.ProfilePhoto)
                .HasMaxLength(500)
                .HasColumnName("profile_photo");
            entity.Property(e => e.ResumePath)
                .HasMaxLength(500)
                .HasColumnName("resume_path");
            entity.Property(e => e.ResumeUploadedAt).HasColumnName("resume_uploaded_at");
            entity.Property(e => e.SalaryMin)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("salary_min");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithOne(p => p.UserProfile)
                .HasForeignKey<UserProfile>(d => d.UserId)
                .HasConstraintName("FK__UserProfi__user___44FF419A");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId }).HasName("PK__UserRole__6EDEA153FA53D7E2");

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.AssignedAt)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("assigned_at");
            entity.Property(e => e.RevokedAt).HasColumnName("revoked_at");

            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__UserRoles__role___72C60C4A");

            entity.HasOne(d => d.User).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__UserRoles__user___71D1E811");
        });

        modelBuilder.Entity<UserSkill>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.SkillId }).HasName("PK__UserSkil__36059F38C3490022");

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.SkillId).HasColumnName("skill_id");
            entity.Property(e => e.Proficiency).HasColumnName("proficiency");
            entity.Property(e => e.YearsExperience).HasColumnName("years_experience");

            entity.HasOne(d => d.Skill).WithMany(p => p.UserSkills)
                .HasForeignKey(d => d.SkillId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__UserSkill__skill__7B5B524B");

            entity.HasOne(d => d.User).WithMany(p => p.UserSkills)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__UserSkill__user___7A672E12");
        });

        modelBuilder.Entity<UsersAudit>(entity =>
        {
            entity.HasKey(e => e.AuditId).HasName("PK__UsersAud__5AF33E337E8CA838");

            entity.ToTable("UsersAudit");

            entity.Property(e => e.AuditId).HasColumnName("audit_id");
            entity.Property(e => e.Action)
                .HasMaxLength(255)
                .HasColumnName("action");
            entity.Property(e => e.IpAddress)
                .HasMaxLength(50)
                .HasColumnName("ip_address");
            entity.Property(e => e.OccurredAt)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("occurred_at");
            entity.Property(e => e.SessionId)
                .HasMaxLength(100)
                .HasColumnName("session_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User)
                .WithMany(p => p.UsersAudits)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)    // ← المهم
                .HasConstraintName("FK__UsersAudi__user___0C85DE4D");
        });
        // ========= UserSavedJobs (جدول ربط: Users <-> Jobs) =========
        modelBuilder.Entity<UserSavedJob>(entity =>
        {
            entity.ToTable("UserSavedJobs");

            entity.HasKey(e => new { e.UserId, e.JobId })
                  .HasName("PK_UserSavedJobs");

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.JobId).HasColumnName("job_id");
            entity.Property(e => e.SavedAt)
                  .HasColumnName("saved_at")
                  .HasDefaultValueSql("(sysutcdatetime())");

            // علاقة مع Users
            entity.HasOne(e => e.User)
                  .WithMany(u => u.SavedJobs)   
                  .HasForeignKey(e => e.UserId)
                  .HasConstraintName("FK_UserSavedJobs_Users");

            // علاقة مع Jobs
            entity.HasOne(e => e.Job)
                  .WithMany(j => j.SavedByUsers)   
                  .HasForeignKey(e => e.JobId)
                  .HasConstraintName("FK_UserSavedJobs_Jobs");
        });



        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
