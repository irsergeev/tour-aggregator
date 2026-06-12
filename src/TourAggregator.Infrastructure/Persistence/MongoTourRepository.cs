using Microsoft.Extensions.Options;
using MongoDB.Driver;
using TourAggregator.Domain.Entities;
using TourAggregator.Domain.Enums;
using TourAggregator.Domain.Filters;
using TourAggregator.Domain.Repositories;

namespace TourAggregator.Infrastructure.Persistence;

public sealed class MongoTourRepository : ITourRepository
{
    private readonly IMongoCollection<AggregatedTourDocument> _collection;

    public MongoTourRepository(IMongoClient mongoClient, IOptions<MongoDbSettings> settings)
    {
        var mongoSettings = settings.Value;
        var database = mongoClient.GetDatabase(mongoSettings.DatabaseName);
        _collection = database.GetCollection<AggregatedTourDocument>(mongoSettings.ToursCollectionName);

        _collection.Indexes.CreateOne(new CreateIndexModel<AggregatedTourDocument>(
            Builders<AggregatedTourDocument>.IndexKeys
                .Ascending(x => x.Source)
                .Ascending(x => x.ExternalId),
            new CreateIndexOptions { Unique = true }));
    }

    public async Task UpsertManyAsync(IReadOnlyCollection<AggregatedTour> tours, CancellationToken cancellationToken = default)
    {
        if (tours.Count == 0)
        {
            return;
        }

        var writes = tours.Select(tour =>
        {
            var filter = Builders<AggregatedTourDocument>.Filter.And(
                Builders<AggregatedTourDocument>.Filter.Eq(x => x.Source, tour.Source),
                Builders<AggregatedTourDocument>.Filter.Eq(x => x.ExternalId, tour.ExternalId));

            var update = Builders<AggregatedTourDocument>.Update
                .Set(x => x.Source, tour.Source)
                .Set(x => x.ExternalId, tour.ExternalId)
                .Set(x => x.Title, tour.Title)
                .Set(x => x.SourceUrl, tour.SourceUrl)
                .Set(x => x.ActivityDateStart, tour.ActivityDateStart)
                .Set(x => x.ActivityDateEnd, tour.ActivityDateEnd)
                .Set(x => x.DurationNights, tour.DurationNights)
                .Set(x => x.ActivityTypes, tour.ActivityTypes.ToList())
                .Set(x => x.StartLocation, tour.StartLocation)
                .Set(x => x.DestinationLocation, tour.DestinationLocation)
                .Set(x => x.PriceRub, tour.PriceRub)
                .Set(x => x.SyncedAt, tour.SyncedAt);

            return new UpdateOneModel<AggregatedTourDocument>(filter, update) { IsUpsert = true };
        });

        await _collection.BulkWriteAsync(writes, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<AggregatedTour>> SearchAsync(TourSearchFilter filter, CancellationToken cancellationToken = default)
    {
        var builder = Builders<AggregatedTourDocument>.Filter;
        var filters = new List<FilterDefinition<AggregatedTourDocument>>();

        if (filter.ActivityDateFrom is not null)
        {
            filters.Add(builder.Gte(x => x.ActivityDateStart, filter.ActivityDateFrom));
        }

        if (filter.ActivityDateTo is not null)
        {
            filters.Add(builder.Lte(x => x.ActivityDateStart, filter.ActivityDateTo));
        }

        if (filter.DurationNights is not null)
        {
            filters.Add(builder.Eq(x => x.DurationNights, filter.DurationNights));
        }

        if (!string.IsNullOrWhiteSpace(filter.ActivityType))
        {
            var activityType = filter.ActivityType.Trim();
            filters.Add(builder.AnyEq(x => x.ActivityTypes, activityType));
        }

        if (!string.IsNullOrWhiteSpace(filter.StartLocation))
        {
            var pattern = BuildContainsRegex(filter.StartLocation);
            filters.Add(builder.Regex(x => x.StartLocation, pattern));
        }

        if (!string.IsNullOrWhiteSpace(filter.DestinationLocation))
        {
            var pattern = BuildContainsRegex(filter.DestinationLocation);
            filters.Add(builder.Regex(x => x.DestinationLocation, pattern));
        }

        var mongoFilter = filters.Count == 0
            ? builder.Empty
            : builder.And(filters);

        var documents = await _collection
            .Find(mongoFilter)
            .SortBy(x => x.ActivityDateStart)
            .ThenBy(x => x.Title)
            .ToListAsync(cancellationToken);

        return documents.Select(MapToEntity).ToList();
    }

    public async Task DeleteBySourceExceptAsync(
        TourSource source,
        IReadOnlyCollection<string> externalIds,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<AggregatedTourDocument>.Filter.And(
            Builders<AggregatedTourDocument>.Filter.Eq(x => x.Source, source),
            Builders<AggregatedTourDocument>.Filter.Nin(x => x.ExternalId, externalIds.ToList()));

        await _collection.DeleteManyAsync(filter, cancellationToken);
    }

    private static AggregatedTour MapToEntity(AggregatedTourDocument document) =>
        new()
        {
            Id = document.Id,
            Source = document.Source,
            ExternalId = document.ExternalId,
            Title = document.Title,
            SourceUrl = document.SourceUrl,
            ActivityDateStart = document.ActivityDateStart,
            ActivityDateEnd = document.ActivityDateEnd,
            DurationNights = document.DurationNights,
            ActivityTypes = document.ActivityTypes,
            StartLocation = document.StartLocation,
            DestinationLocation = document.DestinationLocation,
            PriceRub = document.PriceRub,
            SyncedAt = document.SyncedAt
        };

    private static MongoDB.Bson.BsonRegularExpression BuildContainsRegex(string value) =>
        new($".*{System.Text.RegularExpressions.Regex.Escape(value.Trim())}.*", "i");
}
