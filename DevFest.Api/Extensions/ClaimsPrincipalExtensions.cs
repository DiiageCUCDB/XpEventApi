using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DevFest.Domain.Enums;
using DevFest.Domain.Exceptions;

namespace DevFest.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid UserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                    ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(value, out var id)
            ? id
            : throw new DomainError(DomainErrorKind.Unauthorized, "Unauthenticated");
    }

    public static bool IsOrganizer(this ClaimsPrincipal user) => user.IsInRole(nameof(Role.ORGANIZER));
}
