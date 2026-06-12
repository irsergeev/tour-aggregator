using TourAggregator.Domain.Enums;

namespace TourAggregator.Domain.Entities;

public class AggregatedTour
{
    public string Id { get; set; } = string.Empty;

    public TourSource Source { get; set; }

    public string ExternalId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string SourceUrl { get; set; } = string.Empty;

    public DateOnly? ActivityDateStart { get; set; }

    public DateOnly? ActivityDateEnd { get; set; }

    public int? DurationNights { get; set; }

    public IReadOnlyList<string> ActivityTypes { get; set; } = [];

    public string? StartLocation { get; set; }

    public string? DestinationLocation { get; set; }

    public decimal? PriceRub { get; set; }

    public DateTime SyncedAt { get; set; }
}
