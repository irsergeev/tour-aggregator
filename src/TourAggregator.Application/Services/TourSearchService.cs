using TourAggregator.Application.DTOs;
using TourAggregator.Domain.Filters;
using TourAggregator.Domain.Repositories;

namespace TourAggregator.Application.Services;

public sealed class TourSearchService(ITourRepository tourRepository) : ITourSearchService
{
    public async Task<IReadOnlyList<TourDto>> SearchAsync(TourSearchRequest request, CancellationToken cancellationToken = default)
    {
        var filter = new TourSearchFilter
        {
            ActivityDateFrom = request.ActivityDateFrom,
            ActivityDateTo = request.ActivityDateTo,
            DurationNights = request.DurationNights,
            ActivityType = request.ActivityType,
            StartLocation = request.StartLocation,
            DestinationLocation = request.DestinationLocation
        };

        var tours = await tourRepository.SearchAsync(filter, cancellationToken);

        return tours
            .Select(t => new TourDto(
                t.Id,
                t.Source.ToString(),
                t.Title,
                t.SourceUrl,
                t.ActivityDateStart,
                t.ActivityDateEnd,
                t.DurationNights,
                t.ActivityTypes,
                t.StartLocation,
                t.DestinationLocation,
                t.PriceRub,
                t.SyncedAt))
            .ToList();
    }
}
