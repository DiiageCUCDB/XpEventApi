using DevFest.Redis.Models;

namespace DevFest.Redis.Interfaces;

/// <summary>Opaque refresh tokens, stored by hash. A token works once; reusing a rotated one revokes its family.</summary>
public interface IRefreshTokenStore
{
    Task IssueAsync(string tokenHash, Guid userId, Guid familyId, int ttlSeconds, CancellationToken ct = default);
    Task<RotateResult> RotateAsync(string oldHash, string newHash, int ttlSeconds, CancellationToken ct = default);
    Task RevokeByTokenAsync(string tokenHash, CancellationToken ct = default);
}
