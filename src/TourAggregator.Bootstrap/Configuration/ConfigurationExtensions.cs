using Microsoft.Extensions.Configuration;

namespace TourAggregator.Bootstrap.Configuration;

public static class ConfigurationExtensions
{
    public static T GetSectionNotNull<T>(this IConfiguration configuration, string sectionName)
    {
        var section = configuration.GetSection(sectionName);
        if (!section.Exists())
        {
            throw new InvalidOperationException($"Configuration section '{sectionName}' is missing.");
        }

        var settings = section.Get<T>();
        if (settings is null)
        {
            throw new InvalidOperationException($"Configuration section '{sectionName}' could not be bound to {typeof(T).Name}.");
        }

        return settings;
    }
}

