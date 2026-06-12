using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TourAggregator.Domain.Providers;

namespace TourAggregator.Integration.Vpoxod;

public static class DependencyInjection
{
    public static IServiceCollection AddVpoxodIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<VpoxodOptions>(configuration.GetSection(VpoxodOptions.SectionName));
        services.AddHttpClient<VpoxodTourProvider>();
        services.AddTransient<ITourProvider>(sp => sp.GetRequiredService<VpoxodTourProvider>());
        return services;
    }
}
