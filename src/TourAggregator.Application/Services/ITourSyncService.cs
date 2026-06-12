namespace TourAggregator.Application.Services;

public interface ITourSyncService
{
    Task SyncAllProvidersAsync(CancellationToken cancellationToken = default);
}
