namespace TourAggregator.Integration.Vostok;

public class VostokOptions
{
    public const string SectionName = "Integrations:Vostok";

    public string BaseUrl { get; set; } = "https://xn-----7kcgdhiahtc3a6adsa4cs.xn--p1ai";

    public int MaxListingPages { get; set; } = 10;

    public int RequestDelayMs { get; set; } = 500;
}
