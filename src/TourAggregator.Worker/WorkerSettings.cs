namespace TourAggregator.Worker;

public class WorkerSettings
{
    public const string SectionName = "Worker";

    public required string CronExpression { get; set; }

    public required bool RunOnStartup { get; set; }
}
