using Microsoft.Extensions.Logging;
using TourAggregator.Domain.Providers;
using TourAggregator.Domain.Repositories;

namespace TourAggregator.Application.Services;

public sealed class TourSyncService(
    IEnumerable<ITourProvider> providers,
    ITourRepository tourRepository,
    ILogger<TourSyncService> logger) : ITourSyncService
{
    public async Task SyncAllProvidersAsync(CancellationToken cancellationToken = default)
    {
        foreach (var provider in providers)
        {
            logger.LogInformation("Sync started for provider {Provider}", provider.Source);

            try
            {
                var tours = await provider.FetchToursAsync(cancellationToken);
                var syncedAt = DateTime.UtcNow;

                foreach (var tour in tours)
                {
                    tour.SyncedAt = syncedAt;
                }

                await tourRepository.UpsertManyAsync(tours, cancellationToken);
                await tourRepository.DeleteBySourceExceptAsync(
                    provider.Source,
                    tours.Select(t => t.ExternalId).ToList(),
                    cancellationToken);

                logger.LogInformation(
                    "Sync completed for provider {Provider}: {Count} tours",
                    provider.Source,
                    tours.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Sync failed for provider {Provider}", provider.Source);
            }
        }
    }
}
