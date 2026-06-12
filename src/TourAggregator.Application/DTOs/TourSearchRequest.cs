namespace TourAggregator.Application.DTOs;

public class TourSearchRequest
{
    public DateOnly? ActivityDateFrom { get; init; }

    public DateOnly? ActivityDateTo { get; init; }

    public int? DurationNights { get; init; }

    public string? ActivityType { get; init; }

    public string? StartLocation { get; init; }

    public string? DestinationLocation { get; init; }
}
