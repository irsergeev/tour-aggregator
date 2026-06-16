using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;

namespace TourAggregator.Integration.TurclubPik.Parsing;

internal sealed record TurclubPikParsedEvent(
    string ExternalId,
    string Title,
    string SourceUrl,
    DateOnly? ActivityDateStart,
    DateOnly? ActivityDateEnd,
    int? DurationNights,
    IReadOnlyList<string> ActivityTypes,
    string? StartLocation,
    string? DestinationLocation,
    decimal? PriceRub);

internal static class TurclubPikSearchParser
{
    private static readonly Regex JsonLdRegex = new(
        "<script[^>]*type=\"application/ld\\+json\"[^>]*>(?<json>[\\s\\S]*?)</script>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static IReadOnlyList<TurclubPikParsedEvent> ParseSearchPage(string html)
    {
        var events = new List<TurclubPikParsedEvent>();

        foreach (Match match in JsonLdRegex.Matches(html))
        {
            var json = HttpUtility.HtmlDecode(match.Groups["json"].Value);

            if (string.IsNullOrWhiteSpace(json) || !json.Contains("\"@type\":\"Event\"", StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                if (!IsEvent(root))
                {
                    continue;
                }

                var title = root.GetStringOrNull("name")?.Trim();
                var url = root.GetStringOrNull("url")?.Trim();

                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(url))
                {
                    continue;
                }

                var externalId = ExtractExternalId(url);

                var startDate = ParseDateOnly(root.GetStringOrNull("startDate"));
                var endDate = ParseDateOnly(root.GetStringOrNull("endDate"));
                int? durationNights = (startDate is not null && endDate is not null)
                    ? Math.Max(0, endDate.Value.DayNumber - startDate.Value.DayNumber)
                    : null;

                var locationName = root.TryGetProperty("location", out var location) && location.ValueKind == JsonValueKind.Object
                    ? location.GetStringOrNull("name")?.Trim()
                    : null;

                var offersPrice = ExtractPriceRub(root);
                var activityTypes = DetectActivityTypesFromUrl(url);

                events.Add(new TurclubPikParsedEvent(
                    externalId,
                    title,
                    url,
                    startDate,
                    endDate,
                    durationNights,
                    activityTypes,
                    locationName,
                    locationName,
                    offersPrice));
            }
            catch (JsonException)
            {
                // ignore malformed blocks
            }
        }

        return events;
    }

    private static bool IsEvent(JsonElement element) =>
        element.TryGetProperty("@type", out var type) &&
        type.ValueKind == JsonValueKind.String &&
        string.Equals(type.GetString(), "Event", StringComparison.OrdinalIgnoreCase);

    private static string ExtractExternalId(string url)
    {
        // Prefer #trip-XXXX (specific departure), fallback to path
        var uri = new Uri(url);
        if (!string.IsNullOrWhiteSpace(uri.Fragment))
        {
            var fragment = uri.Fragment.TrimStart('#');
            var match = Regex.Match(fragment, "trip-(\\d+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
        }

        return uri.AbsolutePath.Trim('/').Replace('/', ':');
    }

    private static DateOnly? ParseDateOnly(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed)
            ? DateOnly.FromDateTime(parsed)
            : null;
    }

    private static decimal? ExtractPriceRub(JsonElement root)
    {
        if (!root.TryGetProperty("offers", out var offers) || offers.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (offers.TryGetProperty("priceCurrency", out var currency) &&
            currency.ValueKind == JsonValueKind.String &&
            !string.Equals(currency.GetString(), "RUB", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!offers.TryGetProperty("price", out var price))
        {
            return null;
        }

        if (price.ValueKind == JsonValueKind.Number && price.TryGetDecimal(out var number))
        {
            return number <= 0 ? null : number;
        }

        if (price.ValueKind == JsonValueKind.String && decimal.TryParse(price.GetString(), out var parsed))
        {
            return parsed <= 0 ? null : parsed;
        }

        return null;
    }

    private static IReadOnlyList<string> DetectActivityTypesFromUrl(string url)
    {
        // Minimal heuristic based on route URL segments
        var lower = url.ToLowerInvariant();
        var types = new List<string>();

        if (lower.Contains("/splav"))
        {
            types.Add("Сплав");
        }
        else if (lower.Contains("/velo"))
        {
            types.Add("Вело");
        }
        else if (lower.Contains("/voshozhden") || lower.Contains("elbrus") || lower.Contains("kazbek"))
        {
            types.Add("Восхождение");
        }
        else if (lower.Contains("sup") || lower.Contains("sap"))
        {
            types.Add("Сап");
        }
        else if (lower.Contains("kayak") || lower.Contains("kajak") || lower.Contains("kaya"))
        {
            types.Add("Каяк");
        }
        else
        {
            types.Add("Пеший поход");
        }

        return types.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}

internal static class TurclubPikJsonExtensions
{
    public static string? GetStringOrNull(this JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}

