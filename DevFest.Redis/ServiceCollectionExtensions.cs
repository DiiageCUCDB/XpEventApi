using DevFest.Application.Common;
using DevFest.Application.Modules.Identity;
using DevFest.Application.Modules.Notifications;
using DevFest.Redis.Client;
using DevFest.Redis.Configuration;
using DevFest.Redis.Interfaces;
using DevFest.Redis.Modules.Identity;
using DevFest.Redis.Modules.Notifications;
using DevFest.Redis.Store;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace DevFest.Redis;

public static class RedisServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IConnectionMultiplexer"/> (singleton) and <see cref="IRedisClient"/>,
    /// configured from the "Redis" section of the configuration.
    /// </summary>
    public static IServiceCollection AddRedis(this IServiceCollection services, IConfiguration configuration)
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
        services.AddSingleton<IReminderLedger, ReminderLedger>();
        services.AddRateLimitStore(configuration);

        return services;
    }

    /// <summary>Registers the token-bucket store selected by "RateLimiting:Store" (Memory or Redis).</summary>
    public static IServiceCollection AddRateLimitStore(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("RateLimiting");
        var store = section["Store"] ?? "Memory";
        if (store.Equals("Redis", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton<IRateLimiter, RedisRateLimitStore>();
        else if (store.Equals("Memory", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton<IRateLimiter, InMemoryRateLimitStore>();
        else
            throw new InvalidOperationException("RateLimiting:Store must be 'Memory' or 'Redis'.");

        return services;
    }
}