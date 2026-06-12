namespace TourAggregator.Integration.Vpoxod;

public class VpoxodOptions
{
    public const string SectionName = "Integrations:Vpoxod";

    public string BaseUrl { get; set; } = "https://www.vpoxod.ru";

    public int PerPage { get; set; } = 24;

    public int MaxPages { get; set; } = 30;

    public int RequestDelayMs { get; set; } = 500;

    public bool EnrichStartLocation { get; set; } = true;
}
