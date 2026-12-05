using DevFest.Domain.Redis;

namespace DevFest.Redis.Interfaces;

public interface IRateLimitStore
{
    Task<RateLimitDecision> TryConsumeAsync(string key, CancellationToken cancellationToken = default);
}