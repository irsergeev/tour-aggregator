using Microsoft.Extensions.DependencyInjection;
using TourAggregator.Application.Services;

namespace TourAggregator.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITourSearchService, TourSearchService>();
        services.AddScoped<ITourSyncService, TourSyncService>();
        return services;
    }
}
