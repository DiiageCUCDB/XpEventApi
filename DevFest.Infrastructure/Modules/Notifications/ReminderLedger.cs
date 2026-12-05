using DevFest.Application.Modules.Notifications;
using DevFest.Redis.Configuration;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace DevFest.Infrastructure.Modules.Notifications;

/// <summary>Redis SET NX claim: only one replica/instance can send a given reminder threshold.</summary>
public sealed class ReminderLedger(IConnectionMultiplexer redis, IOptions<RedisOptions> options) : IReminderLedger
{
    private static readonly TimeSpan Ttl = TimeSpan.FromDays(14);

    private string Key(string key) => $"{options.Value.KeyPrefix}reminder:{key}";

    public Task<bool> ClaimAsync(string key, DateTimeOffset now, CancellationToken ct = default) =>
        redis.GetDatabase(options.Value.Database).StringSetAsync(Key(key), now.ToUnixTimeSeconds(), Ttl, When.NotExists);

    public Task ReleaseAsync(string key, CancellationToken ct = default) =>
        redis.GetDatabase(options.Value.Database).KeyDeleteAsync(Key(key));
}
