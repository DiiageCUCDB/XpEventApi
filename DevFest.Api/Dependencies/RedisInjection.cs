using DevFest.Application.Modules.Identity;
using DevFest.Infrastructure.Modules.Identity;
using DevFest.Redis.Client;
using DevFest.Redis.Configuration;
using DevFest.Redis.Interfaces;
using DevFest.Redis.Store;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace DevFest.Api.Dependencies;

public static class RedisInjection
{
    /// <summary>
    /// Registers <see cref="IConnectionMultiplexer"/> (singleton) and <see cref="IRedisClient"/>,
    /// configured from the "Redis" section of the configuration.
    /// </summary>
    public static IServiceCollection AddRedisClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RedisOptions>()
            .Bind(configuration.GetSection(RedisOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), "Redis:ConnectionString must be set.")
            .ValidateOnStart();

        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<RedisOptions>>().Value;
            var config = ConfigurationOptions.Parse(options.ConnectionString);
            config.AbortOnConnectFail = false; // keep retrying in the background instead of crashing at startup
            config.ConnectTimeout = options.ConnectTimeoutMs;
            return ConnectionMultiplexer.Connect(config);
        });

        services.AddSingleton<IRedisClient, RedisClient>();
        services.AddSingleton<IRefreshTokenStore, RedisRefreshTokenStore>();

        return services;
    }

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