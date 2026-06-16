using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TourAggregator.Bootstrap.Configuration;
using TourAggregator.Domain.Providers;

namespace TourAggregator.Integration.Vpoxod;

public static class DependencyInjection
{
    public static IServiceCollection AddVpoxodIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSectionNotNull<VpoxodOptions>(VpoxodOptions.SectionName);
        services.AddSingleton(settings);

        services.AddHttpClient(nameof(VpoxodTourProvider), client =>
        {
            client.BaseAddress = new Uri(settings.BaseUrl);
        });

        services.AddSingleton<ITourProvider, VpoxodTourProvider>();
        return services;
    }
}
