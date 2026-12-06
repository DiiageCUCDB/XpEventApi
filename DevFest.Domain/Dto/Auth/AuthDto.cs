using System.ComponentModel.DataAnnotations;

namespace DevFest.Domain.Dto;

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

public sealed record SessionResponse(string AccessToken, string RefreshToken, int ExpiresIn, SessionUserResponse User);
