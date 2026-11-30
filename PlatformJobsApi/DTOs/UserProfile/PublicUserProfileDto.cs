namespace PlatformJobsApi.DTOs.UserProfile;

// Deliberate public allowlist; never serialize the private profile DTO anonymously.
public sealed record PublicUserProfileDto(int UserId, string FullName, string? Bio, string? ProfilePhoto,
    List<UserSkillDto> Skills, List<string> Languages);
