namespace TourAggregator.Integration.Vostok;

public class VostokOptions
{
    public const string SectionName = "Integrations:Vostok";

    public required string BaseUrl { get; set; }

    public required int MaxListingPages { get; set; }

    public required int RequestDelayMs { get; set; }
}
