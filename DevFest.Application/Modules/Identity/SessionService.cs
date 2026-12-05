using DatabaseExtensions.Domain.Modules.Identity;

namespace DatabaseExtensions.Application.Modules.Identity;

public sealed record SessionUser(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);

public sealed record AuthSession(string AccessToken, string RefreshToken, int ExpiresIn, SessionUser User);

public sealed class SessionService(ITokenIssuer tokens, IRefreshTokenStore refreshStore, AuthConfig config)
{
    /// <summary>New login: new token family.</summary>
    public async Task<AuthSession> StartAsync(User user, CancellationToken ct = default)
    {
        var rt = RefreshToken.New();
        await refreshStore.IssueAsync(rt.Hash, user.Id, Guid.NewGuid(), config.RefreshTtlSeconds, ct);
        return await BuildAsync(user, rt.Token, ct);
    }

    /// <summary>Used by refresh: the new refresh token was already stored by <c>RotateAsync</c>.</summary>
    public Task<AuthSession> ContinueAsync(User user, string refreshToken, CancellationToken ct = default) =>
        BuildAsync(user, refreshToken, ct);

    private async Task<AuthSession> BuildAsync(User user, string refreshToken, CancellationToken ct)
    {
        var roles = user.Roles.Select(r => r.ToString()).ToList();
        var access = await tokens.SignAccessAsync(new AccessClaims(user.Id, roles), ct);
        return new AuthSession(
            access.Token,
            refreshToken,
            access.ExpiresInSeconds,
            new SessionUser(user.Id, user.Email, user.DisplayName, roles));
    }
}
