using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

public class UserRepository : IUserRepository
{
    private readonly PlatformJobsContext _context;
    public UserRepository(PlatformJobsContext context) => _context = context;

    public Task<User?> GetByIdAsync(int userId) =>
        _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);

    public Task<User?> GetByEmailAsync(string email) =>
        _context.Users.FirstOrDefaultAsync(u => u.Email == email);

    public Task<bool> EmailExistsAsync(string email) =>
        _context.Users.AnyAsync(u => u.Email == email);

    public Task<bool> NationalNumberExistsAsync(string nationalNumber) =>
        _context.Users.AnyAsync(u => u.NationalNumber == nationalNumber);

    public async Task AddAsync(User user)
    {

        if (user.UserProfile == null)
        {
            user.UserProfile = new UserProfile
            {
                EmploymentStatus = "Not Set",
                CreatedAt = DateTime.UtcNow
            };
        }

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

    }

    public async Task UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task<UserProfileDto?> GetUserProfileDtoAsync(int userId)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.UserId == userId) // && u.IsActive  // اختياري
            .Select(u => new UserProfileDto
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Gender = u.UserProfile != null ? u.UserProfile.Gender : null,
                DateOfBirth = u.UserProfile != null ? u.UserProfile.DateOfBirth : null,
                Bio = u.UserProfile != null ? u.UserProfile.Bio : null,
                LinkedInUrl = u.UserProfile != null ? u.UserProfile.LinkedinUrl : null,
                GitHubUrl = u.UserProfile != null ? u.UserProfile.GithubUrl : null,
                ProfilePhoto = u.UserProfile != null ? u.UserProfile.ProfilePhoto : null,
                AddressCity = u.UserProfile != null ? u.UserProfile.AddressCity : null,
                AddressState = u.UserProfile != null ? u.UserProfile.AddressState : null,
                AddressCountry = u.UserProfile != null ? u.UserProfile.AddressCountry : null,
                EmploymentStatus = u.UserProfile != null ? u.UserProfile.EmploymentStatus : null!,
                EducationLevel = u.UserProfile != null ? u.UserProfile.EducationLevel : null,
                EducationField = u.UserProfile != null ? u.UserProfile.EducationField : null,
                ResumePath = u.UserProfile != null ? u.UserProfile.ResumePath : null,
                ResumeUploadedAt = u.UserProfile != null ? u.UserProfile.ResumeUploadedAt : null,
                SalaryMin = u.UserProfile != null ? u.UserProfile.SalaryMin : null,
                Skills = u.UserSkills.Select(us => new UserSkillDto
                {
                    SkillId = us.SkillId,
                    SkillName = us.Skill != null ? us.Skill.SkillName : string.Empty,
                    Proficiency = us.Proficiency,
                    YearsExperience = us.YearsExperience
                }).ToList(),
                Languages = u.UserLanguages.Select(ul => ul.Language).ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task AddAuditAsync(UsersAudit audit)
    {
        if (audit.OccurredAt == default)
            audit.OccurredAt = DateTime.UtcNow;

        _context.UsersAudits.Add(audit); // تأكد اسم الـ DbSet
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeactivateAsync(int userId, int? actorUserId = null, string? ip = null, string? sessionId = null)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId)
                   ?? throw new KeyNotFoundException("User not found.");

        if (!user.IsActive) return false;

        user.IsActive = false;
        user.DeactivatedAt = DateTime.UtcNow;


        _context.UsersAudits.Add(new UsersAudit
        {
            UserId = actorUserId ?? userId,
            Action = actorUserId == null || actorUserId == userId
                     ? "Deactivate Account (Self)"
                     : $"Deactivate Account (By Admin) -> TargetUserId={userId}",
            IpAddress = ip,
            SessionId = sessionId,
            OccurredAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task HardDeleteAsync(int userId, int? actorUserId = null, string? reason = null)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId)
                   ?? throw new KeyNotFoundException("User not found.");
        var action = (actorUserId == null || actorUserId == userId
            ? "Hard Delete Account (Self)" : "Hard Delete Account (By Admin)") + $" -> TargetUserId={userId}";
        if (!string.IsNullOrWhiteSpace(reason)) action += " | Reason=" + reason;
        if (action.Length > 255) throw new ArgumentException("Deletion reason is too long.");
        _context.UsersAudits.Add(new UsersAudit
        {
            UserId = actorUserId == userId ? null : actorUserId,
            Action = action, OccurredAt = DateTime.UtcNow
        });
        _context.Users.Remove(user);
        // Nullable self-audit reference; target ID remains in Action after the row is gone.
        await _context.SaveChangesAsync();
    }
}
