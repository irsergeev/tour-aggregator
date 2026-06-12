using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace TourAggregator.Integration.Vpoxod.Parsing;

internal sealed record VpoxodParsedHike(
    string ExternalId,
    string Title,
    string SourceUrl,
    DateOnly ActivityDateStart,
    DateOnly ActivityDateEnd,
    int DurationNights,
    IReadOnlyList<string> ActivityTypes,
    string? StartLocation,
    string DestinationLocation,
    decimal? PriceRub,
    string RoutePath);

internal static class VpoxodCalendarParser
{
    private static readonly Regex DateRangeRegex = new(
        @"(?<start>\d{2}\.\d{2})(?:\s*-\s*(?<end>\d{2}\.\d{2}))?\.(?<year>\d{4})",
        RegexOptions.Compiled);

    private static readonly Regex DurationDaysRegex = new(
        @"(?<days>\d+)\s*дн",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TypeLinkRegex = new(
        @">([^<]+)</a>",
        RegexOptions.Compiled);

    public static int? ParseLastPage(string html, int perPage)
    {
        var match = Regex.Match(html, @"rel=""last""[^>]*href=""[^""]*page=(\d+)");
        if (match.Success && int.TryParse(match.Groups[1].Value, out var lastPage))
        {
            return lastPage;
        }

        var countMatch = Regex.Match(html, @"Найдено\s+(\d+)\s+дат");
        if (countMatch.Success && int.TryParse(countMatch.Groups[1].Value, out var total))
        {
            return Math.Max(1, (int)Math.Ceiling(total / (double)perPage));
        }

        return null;
    }

    public static IReadOnlyList<VpoxodParsedHike> ParseCalendarPage(string html, string baseUrl)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);

        var rows = document.DocumentNode.SelectNodes("//table[contains(@class,'route_search_table')]//tbody/tr");
        if (rows is null)
        {
            return [];
        }

        var hikes = new List<VpoxodParsedHike>();
        string? region = null;
        string? routeTitle = null;
        string? routePath = null;
        IReadOnlyList<string> activityTypes = [];

        foreach (var row in rows)
        {
            if (HasClass(row, "item_header"))
            {
                region = row.SelectSingleNode(".//ul/li/a[starts-with(@href,'/route/')]")?.InnerText.Trim();
                var routeLink = row.SelectSingleNode(".//ul/li/a[contains(@href,'/route/') and contains(@href,'#')]")
                    ?? row.SelectSingleNode(".//ul/li/a[contains(@href,'/route/')][2]")
                    ?? row.SelectSingleNode(".//ul/li/a[contains(@href,'/route/') and contains(@href,'/')][last()]");

                routeTitle = routeLink?.InnerText.Trim();
                routePath = routeLink?.GetAttributeValue("href", null)?.Split('#')[0];

                activityTypes = row
                    .SelectNodes(".//div[contains(@class,'tippy')]")
                    ?.Select(node => ExtractActivityType(node.GetAttributeValue("title", string.Empty)))
                    .Where(type => !string.IsNullOrWhiteSpace(type))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList() ?? [];

                continue;
            }

            if (string.IsNullOrWhiteSpace(routeTitle))
            {
                continue;
            }

            var dateText = row.SelectSingleNode(".//td[contains(@class,'item_1')]//div")?.InnerText.Trim();
            var durationText = row.SelectSingleNode(".//span[contains(@class,'hint_bottom')]")?.InnerText.Trim();
            var orderHref = row.SelectSingleNode(".//a[contains(@href,'/order?')]")?.GetAttributeValue("href", null);
            var priceText = row.SelectSingleNode(".//td[contains(@class,'table_price')]")?.InnerText;

            if (string.IsNullOrWhiteSpace(dateText) || !TryParseDateRange(dateText, out var startDate, out var endDate))
            {
                continue;
            }

            var hikeId = ExtractHikeId(orderHref);
            if (string.IsNullOrWhiteSpace(hikeId))
            {
                hikeId = $"{routePath}:{startDate:yyyyMMdd}";
            }

            var durationNights = ParseDurationNights(durationText);
            var price = ParsePrice(priceText);
            var absoluteRouteUrl = BuildAbsoluteUrl(baseUrl, routePath);
            var sourceUrl = !string.IsNullOrWhiteSpace(orderHref)
                ? BuildAbsoluteUrl(baseUrl, orderHref)
                : absoluteRouteUrl;
            var destination = string.IsNullOrWhiteSpace(region) ? routeTitle : $"{region}, {routeTitle}";

            hikes.Add(new VpoxodParsedHike(
                hikeId,
                routeTitle,
                sourceUrl,
                startDate,
                endDate,
                durationNights,
                activityTypes,
                region,
                destination,
                price,
                routePath ?? string.Empty));
        }

        return hikes;
    }

    public static string? ParseStartLocation(string aboutHtml)
    {
        var document = new HtmlDocument();
        document.LoadHtml(aboutHtml);

        var heading = document.DocumentNode
            .SelectNodes("//h2|//h3|//h4|//strong")
            ?.FirstOrDefault(node => node.InnerText.Contains("Как добраться", StringComparison.OrdinalIgnoreCase));

        if (heading is null)
        {
            return null;
        }

        var textParts = new List<string>();
        for (var sibling = heading.NextSibling; sibling is not null && textParts.Count < 3; sibling = sibling.NextSibling)
        {
            if (sibling.Name is "h2" or "h3" or "h4")
            {
                break;
            }

            var text = HtmlEntity.DeEntitize(sibling.InnerText).Trim();
            if (!string.IsNullOrWhiteSpace(text))
            {
                textParts.Add(text);
            }
        }

        var result = string.Join(" ", textParts).Trim();
        return string.IsNullOrWhiteSpace(result) ? null : result;
    }

    private static string ExtractActivityType(string titleHtml)
    {
        if (string.IsNullOrWhiteSpace(titleHtml))
        {
            return string.Empty;
        }

        var decoded = WebUtility.HtmlDecode(titleHtml);
        var match = TypeLinkRegex.Match(decoded);
        return match.Success ? match.Groups[1].Value.Trim() : decoded.Trim();
    }

    private static string? ExtractHikeId(string? orderHref)
    {
        if (string.IsNullOrWhiteSpace(orderHref))
        {
            return null;
        }

        var match = Regex.Match(orderHref, @"hike=(\d+)");
        return match.Success ? match.Groups[1].Value : null;
    }

    private static bool TryParseDateRange(string text, out DateOnly start, out DateOnly end)
    {
        start = default;
        end = default;

        var match = DateRangeRegex.Match(text);
        if (!match.Success)
        {
            return false;
        }

        var year = int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
        var startParts = match.Groups["start"].Value.Split('.');
        start = new DateOnly(year, int.Parse(startParts[1]), int.Parse(startParts[0]));

        if (match.Groups["end"].Success)
        {
            var endParts = match.Groups["end"].Value.Split('.');
            end = new DateOnly(year, int.Parse(endParts[1]), int.Parse(endParts[0]));
        }
        else
        {
            end = start;
        }

        return true;
    }

    private static int ParseDurationNights(string? durationText)
    {
        if (string.IsNullOrWhiteSpace(durationText))
        {
            return 0;
        }

        var match = DurationDaysRegex.Match(durationText);
        if (!match.Success)
        {
            return 0;
        }

        var days = int.Parse(match.Groups["days"].Value, CultureInfo.InvariantCulture);
        return Math.Max(0, days - 1);
    }

    private static decimal? ParsePrice(string? priceText)
    {
        if (string.IsNullOrWhiteSpace(priceText))
        {
            return null;
        }

        var digits = new string(priceText.Where(ch => char.IsDigit(ch) || ch is ' ' or '\u00a0').ToArray())
            .Replace(" ", string.Empty)
            .Replace("\u00a0", string.Empty);

        return decimal.TryParse(digits, NumberStyles.Number, CultureInfo.InvariantCulture, out var price)
            ? price
            : null;
    }

    private static bool HasClass(HtmlNode node, string className) =>
        node.GetAttributeValue("class", string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Contains(className, StringComparer.OrdinalIgnoreCase);

    private static string BuildAbsoluteUrl(string baseUrl, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return baseUrl;
        }

        return path.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? path
            : $"{baseUrl.TrimEnd('/')}{path}";
    }
}
