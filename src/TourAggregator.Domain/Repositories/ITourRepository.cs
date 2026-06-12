using TourAggregator.Domain.Entities;
using TourAggregator.Domain.Enums;
using TourAggregator.Domain.Filters;

namespace TourAggregator.Domain.Repositories;

public interface ITourRepository
{
    Task UpsertManyAsync(IReadOnlyCollection<AggregatedTour> tours, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AggregatedTour>> SearchAsync(TourSearchFilter filter, CancellationToken cancellationToken = default);

    Task DeleteBySourceExceptAsync(TourSource source, IReadOnlyCollection<string> externalIds, CancellationToken cancellationToken = default);
}
