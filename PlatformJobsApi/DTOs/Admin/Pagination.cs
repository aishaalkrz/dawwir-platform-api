namespace PlatformJobsApi.DTOs.Admin
{

    public record PaginationRequest(int PageNumber = 1, int PageSize = 20)
    {
        public int Skip => Math.Max(0, (PageNumber - 1) * PageSize);
        public int Take => Math.Clamp(PageSize, 1, 200);
    }

    public record SortRequest(string? SortBy = null, string? SortDir = "desc")
    {
        public bool IsDesc => string.Equals(SortDir, "desc", StringComparison.OrdinalIgnoreCase);
    }

    public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize);
}