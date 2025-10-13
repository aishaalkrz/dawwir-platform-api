namespace PlatformJobsApi.DTOs.Admin
{
    public record AdminUserListItemDto(
     int UserId,
     string FullName,
     string Email,
     bool IsActive,
     DateTime CreatedAt,
     string NationalStatus,
     string avatarUrl
 );

    public record AdminUserDetailDto(
        int UserId,
        string FullName,
        string Email,
        bool IsActive,
        DateTime CreatedAt,
        string NationalNumber,
        string NationalStatus,
        DateTime? DeactivatedAt,
        string? DeactivateReason,
        string? City,
        string? State,
        string? Country,
        string? LinkedinUrl,
        string? GithubUrl,
        decimal? DesiredSalaryMin
    );

    public record AdminUserListRequest(
        AdminUserFilter Filter,
        PaginationRequest Pagination,
        SortRequest Sort
    );

    public record AdminUserListResponse(PagedResult<AdminUserListItemDto> Data);

    // Commands
    public record AdminUserActivateCommand(int UserId);
    public record AdminUserDeactivateCommand(int UserId, string? Reason);
    public record AdminUserHardDeleteCommand(int UserId);

    // Roles (اختياري)
    public record AdminAssignRoleCommand(int UserId, int RoleId);
    public record AdminRevokeRoleCommand(int UserId, int RoleId);
}
