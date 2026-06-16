namespace TourAggregator.Integration.Vpoxod;

public class VpoxodOptions
{
    public const string SectionName = "Integrations:Vpoxod";

    public required string BaseUrl { get; set; }

    public required int PerPage { get; set; }

    public required int MaxPages { get; set; }

    public required int RequestDelayMs { get; set; }

    public required bool EnrichStartLocation { get; set; }
}
