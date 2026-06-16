using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using TourAggregator.Bootstrap.Configuration;
using TourAggregator.Domain.Repositories;
using TourAggregator.Infrastructure.Persistence;

namespace TourAggregator.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var mongoSettings = configuration.GetSectionNotNull<MongoDbSettings>(MongoDbSettings.SectionName);
        services.AddSingleton(mongoSettings);

        services.AddSingleton<IMongoClient>(sp =>
        {
            var settings = sp.GetRequiredService<MongoDbSettings>();
            return new MongoClient(settings.ConnectionString);
        });

        services.AddSingleton<ITourRepository, MongoTourRepository>();
        return services;
    }
}
