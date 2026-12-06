using DevFest.Application.Common;
using DevFest.Application.Configuration;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using DevFest.Domain.Exceptions;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using DevFest.Redis.Interfaces;
using DevFest.Redis.Models;
using Microsoft.Extensions.Options;

namespace DevFest.Application.Services;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher hasher,
    ITokenIssuer tokens,
    IRefreshTokenStore refreshTokens,
    IOptions<AuthOptions> options,
    TimeProvider clock) : IAuthService
{
    private int RefreshTtlSeconds => options.Value.RefreshTtlSeconds;

    public async Task<SessionResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = Emails.Normalize(request.Email);
        if (await users.FindByEmailAsync(email, ct) is not null) throw new EmailAlreadyUsedError();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = await hasher.HashAsync(request.Password, ct),
            DisplayName = request.DisplayName.Trim(),
            Roles = [Role.STUDENT],
            CreatedAt = clock.GetUtcNow(),
        };

        await users.SaveAsync(user, ct);
        return await StartSessionAsync(user, ct);
    }

    public async Task<SessionResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(Emails.Normalize(request.Email), ct);
        var ok = await hasher.VerifyAsync(request.Password, user?.PasswordHash, ct);
        if (user is null || !ok) throw new InvalidCredentialsError();
        return await StartSessionAsync(user, ct);
    }

    public async Task<SessionResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var next = RefreshTokens.New();
        var result = await refreshTokens.RotateAsync(
            RefreshTokens.Hash(request.RefreshToken), next.Hash, RefreshTtlSeconds, ct);

        if (result.Status != RotateStatus.Ok) throw new InvalidRefreshTokenError();

        var user = await users.FindByIdAsync(result.UserId, ct);
        if (user is null)
        {
            await refreshTokens.RevokeByTokenAsync(next.Hash, ct);
            throw new InvalidRefreshTokenError();
        }

        // The new refresh token was already stored by RotateAsync.
        return await BuildSessionAsync(user, next.Token, ct);
    }

    public Task LogoutAsync(RefreshRequest request, CancellationToken ct = default) =>
        refreshTokens.RevokeByTokenAsync(RefreshTokens.Hash(request.RefreshToken), ct);

    public async Task<SessionUserResponse> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId, ct) ?? throw new UserNotFoundError();
        return ToUserResponse(user);
    }

    /// <summary>New login: new token family.</summary>
    private async Task<SessionResponse> StartSessionAsync(User user, CancellationToken ct)
    {
        var refresh = RefreshTokens.New();
        await refreshTokens.IssueAsync(refresh.Hash, user.Id, Guid.NewGuid(), RefreshTtlSeconds, ct);
        return await BuildSessionAsync(user, refresh.Token, ct);
    }

    private async Task<SessionResponse> BuildSessionAsync(User user, string refreshToken, CancellationToken ct)
    {
        var userResponse = ToUserResponse(user);
        var access = await tokens.SignAccessAsync(new AccessClaims(user.Id, userResponse.Roles), ct);
        return new SessionResponse(access.Token, refreshToken, access.ExpiresInSeconds, userResponse);
    }

    private static SessionUserResponse ToUserResponse(User user) =>
        new(user.Id, user.Email, user.DisplayName, user.Roles.Select(r => r.ToString()).ToList());
}
