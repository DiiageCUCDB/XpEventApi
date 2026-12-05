using System.ComponentModel.DataAnnotations;
using DatabaseExtensions.Application.Modules.Identity;

namespace DatabaseExtensions.Api.Contracts;

public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MinLength(10), MaxLength(128)] string Password,
    [Required, MinLength(1), MaxLength(80)] string DisplayName);

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MaxLength(128)] string Password);

public sealed record RefreshRequest(
    [Required, MinLength(20), MaxLength(200)] string RefreshToken);

public sealed record SessionUserResponse(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);

public sealed record SessionResponse(string AccessToken, string RefreshToken, int ExpiresIn, SessionUserResponse User)
{
    public static SessionResponse From(AuthSession session) => new(
        session.AccessToken,
        session.RefreshToken,
        session.ExpiresIn,
        new SessionUserResponse(session.User.Id, session.User.Email, session.User.DisplayName, session.User.Roles));
}
