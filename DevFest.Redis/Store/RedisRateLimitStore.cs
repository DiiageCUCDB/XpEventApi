using DevFest.Application.Common;
using DevFest.Redis.Interfaces;

namespace DevFest.Redis.Store;

public sealed class RedisRateLimitStore(IRedisClient redisClient) : IRateLimiter
{
    public Task<RateLimitResult> ConsumeAsync(string key, RateLimitRule rule, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rule.Capacity);
        if (!double.IsFinite(rule.RefillPerSecond) || rule.RefillPerSecond <= 0)
            throw new ArgumentOutOfRangeException(nameof(rule), "Refill rate must be a positive finite number.");

        var expiryMilliseconds = Math.Max(1000,
            (long)Math.Min(long.MaxValue, Math.Ceiling(rule.Capacity / rule.RefillPerSecond * 2000)));
        return redisClient.TryConsumeRateLimitTokenAsync(
            $"rate-limit:{key}", rule.Capacity, rule.RefillPerSecond, expiryMilliseconds, ct);
    }
}