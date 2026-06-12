using TourAggregator.Domain.Enums;

namespace TourAggregator.Domain.Providers;

public interface ITourProvider
{
    TourSource Source { get; }

    Task<IReadOnlyList<Entities.AggregatedTour>> FetchToursAsync(CancellationToken cancellationToken = default);
}
