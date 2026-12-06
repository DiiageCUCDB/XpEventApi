namespace DevFest.Infrastructure.Interfaces;

public sealed record AccessClaims(Guid Sub, IReadOnlyList<string> Roles);

public interface ITokenIssuer
{
    Task<(string Token, int ExpiresInSeconds)> SignAccessAsync(AccessClaims claims, CancellationToken ct = default);
    Task<AccessClaims?> VerifyAccessAsync(string token, CancellationToken ct = default);
}
