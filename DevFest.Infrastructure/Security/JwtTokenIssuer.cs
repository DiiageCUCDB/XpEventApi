using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DatabaseExtensions.Application.Modules.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DatabaseExtensions.Infrastructure.Security;

public sealed class JwtTokenIssuer(IOptions<JwtOptions> options) : ITokenIssuer
{
    public const string RoleClaim = "role";

    private readonly JwtOptions _options = options.Value;
    private readonly JwtSecurityTokenHandler _handler = new();

    public Task<(string Token, int ExpiresInSeconds)> SignAccessAsync(AccessClaims claims,
        CancellationToken ct = default)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Sub, claims.Sub.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            .. claims.Roles.Select(role => new Claim(RoleClaim, role)),
        ]);

        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: identity.Claims,
            notBefore: now,
            expires: now.AddSeconds(_options.AccessTtlSeconds),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(_options.KeyBytes), SecurityAlgorithms.HmacSha256));

        return Task.FromResult((_handler.WriteToken(token), _options.AccessTtlSeconds));
    }

    public Task<AccessClaims?> VerifyAccessAsync(string token, CancellationToken ct = default)
    {
        try
        {
            var principal = _handler.ValidateToken(token, ValidationParameters(_options), out _);
            var sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                      ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(sub, out var userId)) return Task.FromResult<AccessClaims?>(null);

            var roles = principal.FindAll(RoleClaim).Concat(principal.FindAll(ClaimTypes.Role))
                .Select(c => c.Value).Distinct().ToList();
            return Task.FromResult<AccessClaims?>(new AccessClaims(userId, roles));
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return Task.FromResult<AccessClaims?>(null);
        }
    }

    public static TokenValidationParameters ValidationParameters(JwtOptions options) => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(options.KeyBytes),
        ValidateIssuer = true,
        ValidIssuer = options.Issuer,
        ValidateAudience = true,
        ValidAudience = options.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = JwtRegisteredClaimNames.Sub,
        RoleClaimType = RoleClaim,
    };
}
