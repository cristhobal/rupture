using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Rupture.AspNetCore;

public static class RuptureServiceCollectionExtensions
{
    public static IServiceCollection AddRupture(this IServiceCollection services, IConfiguration? configuration = null)
    {
        if (configuration is not null)
        {
            services.Configure<RuptureOptions>(configuration.GetSection("Rupture"));
        }
        else
        {
            services.AddOptions<RuptureOptions>();
        }

        return services;
    }

    public static IServiceCollection AddRupture(this IServiceCollection services, Action<RuptureOptions> configure)
    {
        services.Configure(configure);
        return services;
    }
}
