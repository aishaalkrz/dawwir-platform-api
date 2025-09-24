using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlatformJobsApi.Data;

public class ExpireJobsService : BackgroundService
{
    private readonly ILogger<ExpireJobsService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeSpan _interval = TimeSpan.FromHours(1);

    public ExpireJobsService(ILogger<ExpireJobsService> logger, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await SweepOnce(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_interval, stoppingToken);
                await SweepOnce(stoppingToken);
            }
            catch (TaskCanceledException) { }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ExpireJobsService crashed sweep");
            }
        }
    }

    private async Task SweepOnce(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformJobsContext>();

        var now = DateTime.Now; // أو DateTime.UtcNow لو تخزن UTC

        var affected = await db.Jobs
            .Where(j =>
                j.JobDeadline != null &&
                j.JobDeadline < now &&
                (j.JobStatus == "Open" || j.JobStatus == "Paused"))
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.JobStatus, "Cancelled"), ct);

        if (affected > 0)
            _logger.LogInformation("Expired {Count} jobs -> Cancelled", affected);
    }
}
