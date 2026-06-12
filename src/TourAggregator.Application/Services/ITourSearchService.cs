using TourAggregator.Application.DTOs;

namespace TourAggregator.Application.Services;

public interface ITourSearchService
{
    Task<IReadOnlyList<TourDto>> SearchAsync(TourSearchRequest request, CancellationToken cancellationToken = default);
}
