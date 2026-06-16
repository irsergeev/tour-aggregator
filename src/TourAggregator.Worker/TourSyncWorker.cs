using Cronos;
using TourAggregator.Application.Services;

namespace TourAggregator.Worker;

public sealed class TourSyncWorker(
    ITourSyncService syncService,
    WorkerSettings settings,
    ILogger<TourSyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cron = CronExpression.Parse(settings.CronExpression, CronFormat.IncludeSeconds);

        if (settings.RunOnStartup)
        {
            await RunSyncAsync(stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTimeOffset.UtcNow;
            var next = cron.GetNextOccurrence(now, TimeZoneInfo.Utc);

            if (next is null)
            {
                logger.LogWarning("Cron expression '{CronExpression}' has no upcoming occurrences", settings.CronExpression);
                return;
            }

            var delay = next.Value - now;
            if (delay > TimeSpan.Zero)
            {
                logger.LogInformation(
                    "Next tour sync scheduled at {NextRunUtc} (in {Delay})",
                    next.Value,
                    delay);

                await Task.Delay(delay, stoppingToken);
            }

            await RunSyncAsync(stoppingToken);
        }
    }

    private async Task RunSyncAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Tour sync worker started at {Time}", DateTimeOffset.UtcNow);

        try
        {
            await syncService.SyncAllProvidersAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tour sync worker failed");
        }

        logger.LogInformation("Tour sync worker finished at {Time}", DateTimeOffset.UtcNow);
    }
}
