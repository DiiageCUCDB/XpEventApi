using DevFest.Redis.Configuration;
using DevFest.Redis.Interfaces;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace DevFest.Redis.Store;

/// <summary>Redis SET NX claim: only one replica/instance can send a given reminder threshold.</summary>
public sealed class RedisReminderLedger(IConnectionMultiplexer redis, IOptions<RedisOptions> options) : IReminderLedger
{
    private static readonly TimeSpan Ttl = TimeSpan.FromDays(14);

    private IDatabase Db => redis.GetDatabase(options.Value.Database);

    private string Key(string key) => $"{options.Value.KeyPrefix}reminder:{key}";

    public Task<bool> ClaimAsync(string key, DateTimeOffset now, CancellationToken ct = default) =>
        Db.StringSetAsync(Key(key), now.ToUnixTimeSeconds(), Ttl, When.NotExists);

    public Task ReleaseAsync(string key, CancellationToken ct = default) =>
        Db.KeyDeleteAsync(Key(key));
}
