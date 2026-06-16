using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TourAggregator.Bootstrap.Configuration;
using TourAggregator.Domain.Providers;

namespace TourAggregator.Integration.Vostok;

public static class DependencyInjection
{
    public static IServiceCollection AddVostokIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSectionNotNull<VostokOptions>(VostokOptions.SectionName);
        services.AddSingleton(settings);

        services.AddHttpClient(nameof(VostokTourProvider), client =>
        {
            client.BaseAddress = new Uri(settings.BaseUrl);
        });

        services.AddSingleton<ITourProvider, VostokTourProvider>();
        return services;
    }
}
