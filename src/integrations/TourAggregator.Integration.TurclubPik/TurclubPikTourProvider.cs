using Microsoft.Extensions.Logging;
using TourAggregator.Domain.Entities;
using TourAggregator.Domain.Enums;
using TourAggregator.Domain.Providers;
using TourAggregator.Integration.TurclubPik.Parsing;

namespace TourAggregator.Integration.TurclubPik;

public sealed class TurclubPikTourProvider(
    IHttpClientFactory httpClientFactory,
    TurclubPikOptions options,
    ILogger<TurclubPikTourProvider> logger) : ITourProvider
{
    public TourSource Source => TourSource.TurclubPik;

    public async Task<IReadOnlyList<AggregatedTour>> FetchToursAsync(CancellationToken cancellationToken = default)
    {
        var settings = options;
        logger.LogInformation("TurclubPik sync started, max pages {MaxPages}", settings.MaxPages);

        var events = new List<TurclubPikParsedEvent>();
        for (var page = 1; page <= settings.MaxPages; page++)
        {
            await Task.Delay(settings.RequestDelayMs, cancellationToken);

            var url = page == 1
                ? $"{settings.BaseUrl.TrimEnd('/')}/search/"
                : $"{settings.BaseUrl.TrimEnd('/')}/search/?page={page}";

            var html = await GetStringAsync(url, cancellationToken);
            var pageEvents = TurclubPikSearchParser.ParseSearchPage(html);
            if (pageEvents.Count == 0)
            {
                break;
            }

            events.AddRange(pageEvents);
        }

        logger.LogInformation("TurclubPik sync fetched {Count} events (raw)", events.Count);

        return events
            .GroupBy(e => e.ExternalId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Select(e => new AggregatedTour
            {
                Source = TourSource.TurclubPik,
                ExternalId = e.ExternalId,
                Title = e.Title,
                SourceUrl = e.SourceUrl,
                ActivityDateStart = e.ActivityDateStart,
                ActivityDateEnd = e.ActivityDateEnd,
                DurationNights = e.DurationNights,
                ActivityTypes = e.ActivityTypes,
                StartLocation = e.StartLocation,
                DestinationLocation = e.DestinationLocation,
                PriceRub = e.PriceRub
            })
            .ToList();
    }

    private async Task<string> GetStringAsync(string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        var httpClient = httpClientFactory.CreateClient(nameof(TurclubPikTourProvider));
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }
}

