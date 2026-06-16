using Microsoft.Extensions.DependencyInjection;
using TourAggregator.Application.Services;

namespace TourAggregator.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Keep stateless services singleton-friendly for BackgroundService injection
        services.AddSingleton<ITourSearchService, TourSearchService>();
        services.AddSingleton<ITourSyncService, TourSyncService>();
        return services;
    }
}
