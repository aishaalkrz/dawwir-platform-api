namespace PlatformJobsApi.DTOs.Admin
{
    public record TimeSeriesPoint(DateTime Date, int Count);

    public record AdminTimeSeriesResponse(
        IReadOnlyList<TimeSeriesPoint> Users,
        IReadOnlyList<TimeSeriesPoint> Jobs,
        IReadOnlyList<TimeSeriesPoint> Orders
    );
}
