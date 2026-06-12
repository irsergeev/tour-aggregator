using TourAggregator.Application.Services;

namespace TourAggregator.Worker;

public sealed class TourSyncWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<TourSyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan SyncInterval = TimeSpan.FromHours(12);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RunSyncAsync(stoppingToken);

        using var timer = new PeriodicTimer(SyncInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunSyncAsync(stoppingToken);
        }
    }

    private async Task RunSyncAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Tour sync worker started at {Time}", DateTimeOffset.UtcNow);

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var syncService = scope.ServiceProvider.GetRequiredService<ITourSyncService>();
            await syncService.SyncAllProvidersAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tour sync worker failed");
        }

        logger.LogInformation("Tour sync worker finished at {Time}", DateTimeOffset.UtcNow);
    }
}
