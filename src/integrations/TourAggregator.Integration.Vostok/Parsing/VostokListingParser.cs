using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace TourAggregator.Integration.Vostok.Parsing;

internal sealed record VostokParsedListing(
    string ExternalId,
    string Title,
    string SourceUrl,
    int? DurationNights,
    IReadOnlyList<string> ActivityTypes,
    string? StartLocation,
    string? DestinationLocation,
    decimal? PriceRub);

internal static class VostokListingParser
{
    private static readonly Regex ListingUrlRegex = new(
        @"/listing/[^""'\s>]+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex DurationDaysRegex = new(
        @"(?<days>\d+)\s*дн",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex DurationHoursRegex = new(
        @"(?<hours>\d{1,2}):(?<minutes>\d{2})\s*ч",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static IReadOnlyList<string> ExtractListingUrls(string html, string baseUrl)
    {
        return ListingUrlRegex
            .Matches(html)
            .Select(match => BuildAbsoluteUrl(baseUrl, match.Value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static VostokParsedListing? ParseListingPage(string html, string url, string baseUrl)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);

        var title = document.DocumentNode.SelectSingleNode("//h1")?.InnerText.Trim()
            ?? document.DocumentNode.SelectSingleNode("//meta[@property='og:title']")?.GetAttributeValue("content", null)?.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        var schema = ParseTouristTripSchema(html);
        var categories = document.DocumentNode
            .SelectNodes("//div[contains(@class,'hp-listing__categories')]//a")
            ?.Select(node => HtmlEntity.DeEntitize(node.InnerText).Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];

        var durationText = document.DocumentNode.SelectSingleNode("//div[contains(@class,'hp-listing__attribute--booking-slot-duration')]")?.InnerText
            ?? document.DocumentNode.SelectSingleNode("//div[contains(@class,'hp-listing__attribute') and contains(.,'Длительность')]")?.InnerText;

        var location = document.DocumentNode.SelectSingleNode("//div[contains(@class,'hp-listing__location')]")?.InnerText.Trim()
            ?? schema?.Address;

        var priceText = document.DocumentNode.SelectSingleNode("//div[contains(@class,'hp-listing__attribute--price')]")?.InnerText;
        var externalId = ExtractExternalId(url);

        return new VostokParsedListing(
            externalId,
            schema?.Name ?? title,
            url,
            ParseDurationNights(durationText),
            categories.Count > 0 ? categories : schema?.Keywords ?? [],
            location,
            schema?.Address ?? location,
            ParsePrice(priceText) ?? schema?.Price);
    }

    private static TouristTripSchema? ParseTouristTripSchema(string html)
    {
        var matches = Regex.Matches(html, @"<script[^>]*type=""application/ld\+json""[^>]*>(.*?)</script>", RegexOptions.Singleline);
        foreach (Match match in matches)
        {
            try
            {
                using var document = JsonDocument.Parse(match.Groups[1].Value);
                var root = document.RootElement;
                if (root.TryGetProperty("@type", out var typeElement) &&
                    typeElement.GetString() == "TouristTrip")
                {
                    return new TouristTripSchema(
                        root.GetPropertyOrDefault("name"),
                        root.GetPropertyOrDefault("address"),
                        root.GetKeywords(),
                        root.TryGetProperty("offers", out var offers) && offers.TryGetProperty("price", out var price)
                            ? decimal.TryParse(price.GetString(), out var parsed) ? parsed : null
                            : null);
                }
            }
            catch (JsonException)
            {
                // ignore malformed blocks
            }
        }

        return null;
    }

    private static string ExtractExternalId(string url)
    {
        var uri = new Uri(url);
        var slug = uri.AbsolutePath.Trim('/').Split('/').LastOrDefault() ?? uri.AbsolutePath;
        return slug;
    }

    private static int? ParseDurationNights(string? durationText)
    {
        if (string.IsNullOrWhiteSpace(durationText))
        {
            return null;
        }

        var daysMatch = DurationDaysRegex.Match(durationText);
        if (daysMatch.Success)
        {
            var days = int.Parse(daysMatch.Groups["days"].Value);
            return Math.Max(0, days - 1);
        }

        if (DurationHoursRegex.IsMatch(durationText))
        {
            return 0;
        }

        return null;
    }

    private static decimal? ParsePrice(string? priceText)
    {
        if (string.IsNullOrWhiteSpace(priceText))
        {
            return null;
        }

        var digits = new string(priceText.Where(char.IsDigit).ToArray());
        return decimal.TryParse(digits, out var price) ? price : null;
    }

    private static string BuildAbsoluteUrl(string baseUrl, string path) =>
        path.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? path
            : $"{baseUrl.TrimEnd('/')}{path}";

    private sealed record TouristTripSchema(string? Name, string? Address, IReadOnlyList<string> Keywords, decimal? Price);
}

internal static class JsonElementExtensions
{
    public static string? GetPropertyOrDefault(this JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) ? value.GetString() : null;

    public static IReadOnlyList<string> GetKeywords(this JsonElement element)
    {
        if (!element.TryGetProperty("keywords", out var keywords) || keywords.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return keywords.EnumerateArray()
            .Select(item => item.GetString())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!)
            .ToList();
    }
}
