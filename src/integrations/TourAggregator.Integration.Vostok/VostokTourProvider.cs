using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TourAggregator.Domain.Entities;
using TourAggregator.Domain.Enums;
using TourAggregator.Domain.Providers;
using TourAggregator.Domain.Metadata;
using TourAggregator.Integration.Vostok.Parsing;

namespace TourAggregator.Integration.Vostok;

public sealed class VostokTourProvider(
    HttpClient httpClient,
    IOptions<VostokOptions> options,
    ILogger<VostokTourProvider> logger) : ITourProvider
{
    public TourSource Source => TourSource.Vostok;

    public async Task<IReadOnlyList<AggregatedTour>> FetchToursAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var listingUrls = await DiscoverListingUrlsAsync(settings, cancellationToken);
        var tours = new List<AggregatedTour>();

        foreach (var listingUrl in listingUrls)
        {
            try
            {
                await Task.Delay(settings.RequestDelayMs, cancellationToken);
                var html = await GetStringAsync(listingUrl, cancellationToken);
                var parsed = VostokListingParser.ParseListingPage(html, listingUrl, settings.BaseUrl);
                if (parsed is null)
                {
                    continue;
                }

                tours.Add(new AggregatedTour
                {
                    Source = TourSource.Vostok,
                    ExternalId = parsed.ExternalId,
                    Title = parsed.Title,
                    SourceUrl = parsed.SourceUrl,
                    ActivityDateStart = null,
                    ActivityDateEnd = null,
                    DurationNights = parsed.DurationNights,
                    ActivityTypes = NormalizeActivityTypes(parsed.ActivityTypes),
                    StartLocation = parsed.StartLocation,
                    DestinationLocation = parsed.DestinationLocation,
                    PriceRub = parsed.PriceRub
                });
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to parse listing {ListingUrl}", listingUrl);
            }
        }

        return tours;
    }

    private async Task<IReadOnlyList<string>> DiscoverListingUrlsAsync(VostokOptions settings, CancellationToken cancellationToken)
    {
        var urls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var page = 1; page <= settings.MaxListingPages; page++)
        {
            var pageUrl = page == 1
                ? $"{settings.BaseUrl.TrimEnd('/')}/listing/"
                : $"{settings.BaseUrl.TrimEnd('/')}/listing/page/{page}/";

            var html = await GetStringAsync(pageUrl, cancellationToken);
            var pageUrls = VostokListingParser.ExtractListingUrls(html, settings.BaseUrl);
            if (pageUrls.Count == 0)
            {
                break;
            }

            foreach (var url in pageUrls)
            {
                urls.Add(url);
            }
        }

        return urls.ToList();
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

    private static IReadOnlyList<string> NormalizeActivityTypes(IReadOnlyList<string> rawTypes)
    {
        if (rawTypes.Count == 0)
        {
            return [];
        }

        return rawTypes
            .Select(type => ActivityTypeCatalog.Vostok
                .FirstOrDefault(known => type.Contains(known, StringComparison.OrdinalIgnoreCase)) ?? type)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
