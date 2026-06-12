namespace TourAggregator.Application.DTOs;

public record TourDto(
    string Id,
    string Source,
    string Title,
    string SourceUrl,
    DateOnly? ActivityDateStart,
    DateOnly? ActivityDateEnd,
    int? DurationNights,
    IReadOnlyList<string> ActivityTypes,
    string? StartLocation,
    string? DestinationLocation,
    decimal? PriceRub,
    DateTime SyncedAt);
