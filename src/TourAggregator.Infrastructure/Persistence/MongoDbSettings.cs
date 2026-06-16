namespace TourAggregator.Infrastructure.Persistence;

public class MongoDbSettings
{
    public const string SectionName = "MongoDb";

    public required string ConnectionString { get; set; }

    public required string DatabaseName { get; set; }

    public required string ToursCollectionName { get; set; }
}
