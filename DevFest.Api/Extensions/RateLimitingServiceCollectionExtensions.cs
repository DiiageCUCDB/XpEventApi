using DevFest.Redis.Configuration;
using DevFest.Redis.Interfaces;
using DevFest.Redis.Store;

namespace DevFest.Api.Extensions;

public static class RateLimitingServiceCollectionExtensions
{
    /// <summary>Registers the token-bucket store selected by "RateLimiting:Store" (Memory or Redis).</summary>
    public static IServiceCollection AddRateLimitStore(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(RateLimitingOptions.SectionName);
        services.AddOptions<RateLimitingOptions>()
            .Bind(section)
            .Validate(o => o.TokenLimit > 0 && o.TokensPerPeriod > 0 && o.ReplenishmentPeriodSeconds > 0,
                "RateLimiting limits must be greater than zero.")
            .ValidateOnStart();

        var store = section["Store"] ?? "Memory";
        if (store.Equals("Redis", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton<IRateLimitStore, RedisRateLimitStore>();
        else if (store.Equals("Memory", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton<IRateLimitStore, InMemoryRateLimitStore>();
        else
            throw new InvalidOperationException("RateLimiting:Store must be 'Memory' or 'Redis'.");

        return services;
    }
}
