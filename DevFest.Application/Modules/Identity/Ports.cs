using DatabaseExtensions.Domain.Modules.Identity;

namespace DatabaseExtensions.Application.Modules.Identity;

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task SaveAsync(User user, CancellationToken ct = default);
}

public sealed record AccessClaims(Guid Sub, IReadOnlyList<string> Roles);

public interface ITokenIssuer
{
    Task<(string Token, int ExpiresInSeconds)> SignAccessAsync(AccessClaims claims, CancellationToken ct = default);
    Task<AccessClaims?> VerifyAccessAsync(string token, CancellationToken ct = default);
}

public interface IPasswordHasher
{
    Task<string> HashAsync(string password, CancellationToken ct = default);

    /// <summary><paramref name="storedHash"/> may be null (unknown user): still spends the same time, then returns false.</summary>
    Task<bool> VerifyAsync(string password, string? storedHash, CancellationToken ct = default);
}

public enum RotateStatus
{
    Ok,
    Reused,
    Unknown,
}

public sealed record RotateResult(RotateStatus Status, Guid UserId, Guid FamilyId);

public interface IRefreshTokenStore
{
    Task IssueAsync(string tokenHash, Guid userId, Guid familyId, int ttlSeconds, CancellationToken ct = default);
    Task<RotateResult> RotateAsync(string oldHash, string newHash, int ttlSeconds, CancellationToken ct = default);
    Task RevokeByTokenAsync(string tokenHash, CancellationToken ct = default);
}

public sealed record AuthConfig(int RefreshTtlSeconds);
