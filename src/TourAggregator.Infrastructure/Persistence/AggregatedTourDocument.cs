using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using TourAggregator.Domain.Enums;

namespace TourAggregator.Infrastructure.Persistence;

internal sealed class AggregatedTourDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public TourSource Source { get; set; }

    public string ExternalId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string SourceUrl { get; set; } = string.Empty;

    public DateOnly? ActivityDateStart { get; set; }

    public DateOnly? ActivityDateEnd { get; set; }

    public int? DurationNights { get; set; }

    public List<string> ActivityTypes { get; set; } = [];

    public string? StartLocation { get; set; }

    public string? DestinationLocation { get; set; }

    public decimal? PriceRub { get; set; }

    public DateTime SyncedAt { get; set; }
}
