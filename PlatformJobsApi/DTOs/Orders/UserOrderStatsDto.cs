namespace PlatformJobsApi.DTOs.Orders
{
    public record UserOrderStatsDto(int Total, int Submitted, int UnderReview, int Interview, int Rejected, int Hired);
}
