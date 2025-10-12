namespace PlatformJobsApi.DTOs.Admin
{
    public record AdminReviewListItemDto(
      int ReviewId,
      int CompanyId,
      string CompanyName,
      int UserId,
      string UserName,
      int Rating,
      string? ReviewText,
      DateTime CreatedAt
  );

    public record AdminReviewListRequest(
        AdminReviewFilter Filter,
        PaginationRequest Pagination,
        SortRequest Sort
    );

    public record AdminReviewListResponse(PagedResult<AdminReviewListItemDto> Data);
}
