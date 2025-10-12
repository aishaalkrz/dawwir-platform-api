namespace PlatformJobsApi.DTOs.Admin
{
    public record AdminJobListItemDto(
      int JobId,
      int CompanyId,
      string CompanyName,
      string Title,
      string JobStatus,
      string JobType,
      string ExperienceLevel,
      bool IsRemote,
      string? City,
      string? State,
      string? Country,
      DateTime PostedAt,
      DateTime? JobDeadline,
      decimal? SalaryMin,
      decimal? SalaryMax,
      int OrdersCount
  );

    public record AdminJobDetailDto(
        int JobId,
        int CompanyId,
        string CompanyName,
        string Title,
        string JobStatus,
        string JobType,
        string ExperienceLevel,
        bool IsRemote,
        string? City,
        string? State,
        string? Country,
        DateTime PostedAt,
        DateTime? JobDeadline,
        decimal? SalaryMin,
        decimal? SalaryMax,
        string? Description,
        string? Benefits,
        IReadOnlyList<string> Categories,
        IReadOnlyList<AdminJobSkillDto> Skills
    );

    public record AdminJobSkillDto(int SkillId, string SkillName, int RequiredProficiency, bool IsMandatory);

    public record AdminJobListRequest(
        AdminJobFilter Filter,
        PaginationRequest Pagination,
        SortRequest Sort
    );

    public record AdminJobListResponse(PagedResult<AdminJobListItemDto> Data);

    // Commands (اختياري)
    public record AdminJobSetStatusCommand(int JobId, int CompanyId, string JobStatus);
}
