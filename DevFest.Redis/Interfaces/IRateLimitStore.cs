using DatabaseExtensions.Domain.Redis;

namespace DatabaseExtensions.Redis.Interfaces;

public interface IRateLimitStore
{
    Task<RateLimitDecision> TryConsumeAsync(string key, CancellationToken cancellationToken = default);
}