using DevFest.Redis.Client;
using DevFest.Redis.Configuration;
using DevFest.Redis.Interfaces;
using DevFest.Redis.Store;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace DevFest.Api.Extensions;

public static class RedisServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IConnectionMultiplexer"/> (singleton), <see cref="IRedisClient"/> and the Redis-backed
    /// stores (refresh tokens, reminder ledger), configured from the "Redis" section.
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
        services.AddSingleton<IReminderLedger, RedisReminderLedger>();

        return services;
    }
}
