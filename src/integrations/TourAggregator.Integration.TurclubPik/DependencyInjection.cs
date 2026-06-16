using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TourAggregator.Bootstrap.Configuration;
using TourAggregator.Domain.Providers;

namespace TourAggregator.Integration.TurclubPik;

public static class DependencyInjection
{
    public static IServiceCollection AddTurclubPikIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSectionNotNull<TurclubPikOptions>(TurclubPikOptions.SectionName);
        services.AddSingleton(settings);

        services.AddHttpClient(nameof(TurclubPikTourProvider), client =>
        {
            client.BaseAddress = new Uri(settings.BaseUrl);
        });

        services.AddSingleton<ITourProvider, TurclubPikTourProvider>();
        return services;
    }
}

