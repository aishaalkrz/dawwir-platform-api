namespace PlatformJobsApi.DTOs.Orders
{
    public record CompanyOrderStatsDto(int Total, int Submitted, int UnderReview, int Interview, int Rejected, int Hired);
}
