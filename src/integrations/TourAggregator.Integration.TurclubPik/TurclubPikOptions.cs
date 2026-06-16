namespace TourAggregator.Integration.TurclubPik;

public class TurclubPikOptions
{
    public const string SectionName = "Integrations:TurclubPik";

    public required string BaseUrl { get; set; }

    public required int MaxPages { get; set; }

    public required int RequestDelayMs { get; set; }
}

