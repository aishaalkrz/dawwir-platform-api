namespace PlatformJobsApi.DTOs.Admin
{
    public record AdminCompanyListItemDto(
     int CompanyId,
     string CompanyName,
     string? Industry,
     string? City,
     string? State,
     string? Country,
     string? LogoUrl,
     string CompanyStatus,   // Approved / Pending / Suspended
     int JobsCount,
     double AverageRating,
     int ReviewsCount
 );

    public record AdminCompanyDetailDto(
        int CompanyId,
        string CompanyName,
        string? Industry,
        string? Description,
        string? Website,
        string? Email,
        string? Phone,
        string? City,
        string? State,
        string? Country,
        string? LogoUrl,
        string SizeRange,
        int? FoundedYear,
        string CompanyStatus,
        double AverageRating,
        int ReviewsCount,
        IReadOnlyList<AdminCompanyMemberDto> Members
    );

    public record AdminCompanyMemberDto(
        int UserId,
        string FullName,
        string Email,
        string RoleName
    );

    public record AdminCompanyListRequest(
        AdminCompanyFilter Filter,
        PaginationRequest Pagination,
        SortRequest Sort
    );

    public record AdminCompanyListResponse(PagedResult<AdminCompanyListItemDto> Data);

    // Commands
    public record AdminCompanyApproveCommand(int CompanyId);
    public record AdminCompanySuspendCommand(int CompanyId, string? Reason);
    public record AdminCompanySetStatusCommand(int CompanyId, string CompanyStatus, string? Reason);
}
