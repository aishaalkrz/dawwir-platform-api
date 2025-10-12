namespace PlatformJobsApi.DTOs.Admin
{
    public record AdminOrderListItemDto(
    int OrderId,
    int JobId,
    int CompanyId,
    string CompanyName,
    string JobTitle,
    int UserId,
    string CandidateName,
    string CandidateEmail,
    string OrderStatus,
    DateTimeOffset SubmittedAt
);

    public record AdminOrderDetailDto(
        int OrderId,
        int JobId,
        int CompanyId,
        string CompanyName,
        string JobTitle,
        int UserId,
        string CandidateName,
        string CandidateEmail,
        string OrderStatus,
        DateTimeOffset SubmittedAt,
        string? ResumePath,
        string? CoverLetter,
        DateTimeOffset? InterviewAt,
        string? Note,
        DateTimeOffset? HiredAt,
        int? HiredForJobId
    );

    public record AdminOrderListRequest(
        AdminOrderFilter Filter,
        PaginationRequest Pagination,
        SortRequest Sort
    );

    public record AdminOrderListResponse(PagedResult<AdminOrderListItemDto> Data);

    // Commands (مثال)
    public record AdminOrderSetStatusCommand(int OrderId, string OrderStatus);
    public record AdminOrderScheduleInterviewCommand(int OrderId, DateTimeOffset InterviewAt, string? Note);
    public record AdminOrderMarkHiredCommand(int OrderId, DateTimeOffset HiredAt, int HiredForJobId);
    public record AdminOrderRejectCommand(int OrderId, string? Note);
}
