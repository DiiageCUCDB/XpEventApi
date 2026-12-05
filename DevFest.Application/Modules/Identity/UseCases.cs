using DatabaseExtensions.Domain.Modules.Identity;

namespace DatabaseExtensions.Application.Modules.Identity;

public sealed record RegisterCommand(string Email, string Password, string DisplayName, DateTimeOffset? Now = null);

public sealed class Register(IUserRepository users, IPasswordHasher hasher, SessionService sessions)
{
    public async Task<AuthSession> ExecuteAsync(RegisterCommand input, CancellationToken ct = default)
    {
        if (await users.FindByEmailAsync(User.NormalizeEmail(input.Email), ct) is not null)
            throw new EmailAlreadyUsedError();

        var user = User.Register(
            Guid.NewGuid(),
            input.Email,
            await hasher.HashAsync(input.Password, ct),
            input.DisplayName,
            input.Now ?? DateTimeOffset.UtcNow);

        await users.SaveAsync(user, ct);
        return await sessions.StartAsync(user, ct);
    }
}

public sealed record LoginCommand(string Email, string Password);

public sealed class Login(IUserRepository users, IPasswordHasher hasher, SessionService sessions)
{
    public async Task<AuthSession> ExecuteAsync(LoginCommand input, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(User.NormalizeEmail(input.Email), ct);
        var ok = await hasher.VerifyAsync(input.Password, user?.PasswordHash, ct);
        if (user is null || !ok) throw new InvalidCredentialsError();
        return await sessions.StartAsync(user, ct);
    }
}

public sealed record RefreshSessionCommand(string RefreshToken);

public sealed class RefreshSession(
    IUserRepository users,
    IRefreshTokenStore store,
    AuthConfig config,
    SessionService sessions)
{
    public async Task<AuthSession> ExecuteAsync(RefreshSessionCommand input, CancellationToken ct = default)
    {
        var next = RefreshToken.New();
        var result = await store.RotateAsync(
            RefreshToken.Hash(input.RefreshToken), next.Hash, config.RefreshTtlSeconds, ct);

        if (result.Status != RotateStatus.Ok) throw new InvalidRefreshTokenError();

        var user = await users.FindByIdAsync(result.UserId, ct);
        if (user is null)
        {
            await store.RevokeByTokenAsync(next.Hash, ct);
            throw new InvalidRefreshTokenError();
        }

        return await sessions.ContinueAsync(user, next.Token, ct);
    }
}

public sealed record LogoutCommand(string RefreshToken);

public sealed class Logout(IRefreshTokenStore store)
{
    public Task ExecuteAsync(LogoutCommand input, CancellationToken ct = default) =>
        store.RevokeByTokenAsync(RefreshToken.Hash(input.RefreshToken), ct);
}

public sealed class GetCurrentUser(IUserRepository users)
{
    public async Task<SessionUser> ExecuteAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId, ct) ?? throw new UserNotFoundError();
        return new SessionUser(user.Id, user.Email, user.DisplayName, user.Roles.Select(r => r.ToString()).ToList());
    }
}
