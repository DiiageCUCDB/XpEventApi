namespace DatabaseExtensions.Domain.Redis;

public sealed record RateLimitDecision(bool Allowed, double RemainingTokens, TimeSpan RetryAfter);