namespace PlatformJobsApi.DTOs.Admin
{

    public record DateRange(DateTime? From = null, DateTime? To = null);

    public record AdminUserFilter(
        string? Search = null,
        bool? IsActive = null,
        DateRange? CreatedAt = null
    );

    public record AdminCompanyFilter(
        string? Search = null,
        string? CompanyStatus = null, // Approved / Pending / Suspended
        string? Country = null
    );

    public record AdminJobFilter(
        string? Search = null,
        string? Status = null,     // open / paused / closed / filled
        bool? IsRemote = null,
        string? Country = null,
        DateRange? PostedAt = null
    );

    public record AdminOrderFilter(
        string? Status = null,     // submitted / shortlisted / interviewed / rejected / hired ...
        DateRange? SubmittedAt = null,
        int? CompanyId = null,
        int? JobId = null
    );

    public record AdminReviewFilter(
        int? CompanyId = null,
        int? MinRating = null,
        DateRange? CreatedAt = null
    );
}