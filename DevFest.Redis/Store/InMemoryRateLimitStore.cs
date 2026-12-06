using System.Collections.Concurrent;
using DevFest.Application.Common;

namespace DevFest.Redis.Store;

public sealed class InMemoryRateLimitStore : IRateLimiter
{
    private const int MaximumTrackedClients = 10_000;
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<string, Bucket> _buckets = new();
    private long _lastCleanupTicks;

    public Task<RateLimitResult> ConsumeAsync(string key, RateLimitRule rule, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rule.Capacity);
        if (!double.IsFinite(rule.RefillPerSecond) || rule.RefillPerSecond <= 0)
            throw new ArgumentOutOfRangeException(nameof(rule), "Refill rate must be a positive finite number.");

        var now = DateTimeOffset.UtcNow;
        var bucket = _buckets.GetOrAdd(key, _ => new Bucket(rule.Capacity, now));
        RateLimitResult decision;

        lock (bucket)
        {
            var elapsedSeconds = Math.Max(0, (now - bucket.LastUpdated).TotalSeconds);
            bucket.Tokens = Math.Min(rule.Capacity, bucket.Tokens + elapsedSeconds * rule.RefillPerSecond);
            bucket.LastUpdated = now;

            if (bucket.Tokens >= 1)
            {
                bucket.Tokens--;
                decision = new RateLimitResult(true, (int)Math.Floor(bucket.Tokens), 0);
            }
            else
            {
                var retryAfterSeconds = (int)Math.Ceiling((1 - bucket.Tokens) / rule.RefillPerSecond);
                decision = new RateLimitResult(false, (int)Math.Floor(bucket.Tokens), retryAfterSeconds);
            }
        }

        RemoveExpiredBuckets(now, rule);
        return Task.FromResult(decision);
    }

    private void RemoveExpiredBuckets(DateTimeOffset now, RateLimitRule rule)
    {
        if (_buckets.Count <= MaximumTrackedClients)
        {
            return;
        }

        var nowTicks = now.UtcDateTime.Ticks;
        var lastCleanupTicks = Interlocked.Read(ref _lastCleanupTicks);
        if (nowTicks - lastCleanupTicks < CleanupInterval.Ticks ||
            Interlocked.CompareExchange(ref _lastCleanupTicks, nowTicks, lastCleanupTicks) != lastCleanupTicks)
        {
            return;
        }

        foreach (var (key, bucket) in _buckets)
        {
            lock (bucket)
            {
                if (now - bucket.LastUpdated >= TimeSpan.FromSeconds(rule.Capacity / rule.RefillPerSecond)
                    && bucket.Tokens >= rule.Capacity)
                {
                    _buckets.TryRemove(key, out _);
                }
            }
        }
    }

    private sealed class Bucket(double tokens, DateTimeOffset lastUpdated)
    {
        public double Tokens { get; set; } = tokens;

        public DateTimeOffset LastUpdated { get; set; } = lastUpdated;
    }
}