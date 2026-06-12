using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TourAggregator.Domain.Entities;
using TourAggregator.Domain.Enums;
using TourAggregator.Domain.Providers;
using TourAggregator.Domain.Metadata;
using TourAggregator.Integration.Vpoxod.Parsing;

namespace TourAggregator.Integration.Vpoxod;

public sealed class VpoxodTourProvider(
    HttpClient httpClient,
    IOptions<VpoxodOptions> options,
    ILogger<VpoxodTourProvider> logger) : ITourProvider
{
    public TourSource Source => TourSource.Vpoxod;

    public async Task<IReadOnlyList<AggregatedTour>> FetchToursAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var firstPageHtml = await GetStringAsync(BuildCalendarUrl(settings, 1), cancellationToken);
        var lastPage = VpoxodCalendarParser.ParseLastPage(firstPageHtml, settings.PerPage) ?? 1;
        var maxPage = Math.Min(lastPage, settings.MaxPages);

        var parsedHikes = new List<VpoxodParsedHike>();
        parsedHikes.AddRange(VpoxodCalendarParser.ParseCalendarPage(firstPageHtml, settings.BaseUrl));

        for (var page = 2; page <= maxPage; page++)
        {
            await Task.Delay(settings.RequestDelayMs, cancellationToken);
            var html = await GetStringAsync(BuildCalendarUrl(settings, page), cancellationToken);
            parsedHikes.AddRange(VpoxodCalendarParser.ParseCalendarPage(html, settings.BaseUrl));
        }

        var startLocations = settings.EnrichStartLocation
            ? await LoadStartLocationsAsync(parsedHikes, settings, cancellationToken)
            : new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        return parsedHikes
            .Select(hike => new AggregatedTour
            {
                Source = TourSource.Vpoxod,
                ExternalId = hike.ExternalId,
                Title = hike.Title,
                SourceUrl = hike.SourceUrl,
                ActivityDateStart = hike.ActivityDateStart,
                ActivityDateEnd = hike.ActivityDateEnd,
                DurationNights = hike.DurationNights,
                ActivityTypes = NormalizeActivityTypes(hike.ActivityTypes),
                StartLocation = startLocations.GetValueOrDefault(hike.RoutePath) ?? hike.StartLocation,
                DestinationLocation = hike.DestinationLocation,
                PriceRub = hike.PriceRub
            })
            .ToList();
    }

    private async Task<Dictionary<string, string?>> LoadStartLocationsAsync(
        IReadOnlyList<VpoxodParsedHike> hikes,
        VpoxodOptions settings,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var routePaths = hikes
            .Select(h => h.RoutePath)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var routePath in routePaths)
        {
            try
            {
                await Task.Delay(settings.RequestDelayMs, cancellationToken);
                var aboutUrl = $"{settings.BaseUrl.TrimEnd('/')}{routePath}/about";
                var aboutHtml = await GetStringAsync(aboutUrl, cancellationToken);
                result[routePath] = VpoxodCalendarParser.ParseStartLocation(aboutHtml);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to load start location for route {RoutePath}", routePath);
                result[routePath] = null;
            }
        }

        return result;
    }

    private async Task<string> GetStringAsync(string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("TourAggregator/1.0 (+https://github.com/tour-aggregator)");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private static string BuildCalendarUrl(VpoxodOptions settings, int page) =>
        $"{settings.BaseUrl.TrimEnd('/')}/route?sort=date&per-page={settings.PerPage}&page={page}";

    private static IReadOnlyList<string> NormalizeActivityTypes(IReadOnlyList<string> rawTypes)
    {
        if (rawTypes.Count == 0)
        {
            return [];
        }

        var normalized = rawTypes
            .Select(type => ActivityTypeCatalog.Vpoxod
                .FirstOrDefault(known => type.Contains(known, StringComparison.OrdinalIgnoreCase)) ?? type)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();

        return normalized;
    }
}
