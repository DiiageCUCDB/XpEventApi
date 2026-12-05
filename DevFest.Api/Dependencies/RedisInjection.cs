using DatabaseExtensions.Redis.Client;
using DatabaseExtensions.Redis.Configuration;
using DatabaseExtensions.Redis.Interfaces;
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

        return services;
    }
}