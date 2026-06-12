using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TourAggregator.Domain.Providers;

namespace TourAggregator.Integration.Vostok;

public static class DependencyInjection
{
    public static IServiceCollection AddVostokIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<VostokOptions>(configuration.GetSection(VostokOptions.SectionName));
        services.AddHttpClient<VostokTourProvider>();
        services.AddTransient<ITourProvider>(sp => sp.GetRequiredService<VostokTourProvider>());
        return services;
    }
}
