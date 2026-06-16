using Microsoft.AspNetCore.Mvc;
using TourAggregator.Application.DTOs;
using TourAggregator.Domain.Metadata;
using TourAggregator.Application.Services;

namespace TourAggregator.API.Controllers;

[ApiController]
[Route("api/tours")]
public class ToursController(ITourSearchService tourSearchService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TourDto>>> Search(
        [FromQuery] DateOnly? activityDateFrom,
        [FromQuery] DateOnly? activityDateTo,
        [FromQuery] int? durationNights,
        [FromQuery] string? activityType,
        [FromQuery] string? startLocation,
        [FromQuery] string? destinationLocation,
        CancellationToken cancellationToken)
    {
        var request = new TourSearchRequest
        {
            ActivityDateFrom = activityDateFrom,
            ActivityDateTo = activityDateTo,
            DurationNights = durationNights,
            ActivityType = activityType,
            StartLocation = startLocation,
            DestinationLocation = destinationLocation
        };

        var tours = await tourSearchService.SearchAsync(request, cancellationToken);
        return Ok(tours);
    }

    [HttpGet("activity-types")]
    public ActionResult<object> GetActivityTypes()
    {
        return Ok(new
        {
            Vpoxod = ActivityTypeCatalog.Vpoxod,
            Vostok = ActivityTypeCatalog.Vostok,
            TurclubPik = ActivityTypeCatalog.TurclubPik
        });
    }
}
