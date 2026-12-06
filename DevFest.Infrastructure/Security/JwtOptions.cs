namespace DevFest.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC signing key, at least 32 bytes. No default: the API refuses to start without one.</summary>
    public string Secret { get; set; } = "";
    public string Issuer { get; set; } = "devfest-api";
    public string Audience { get; set; } = "devfest-app";
    public int AccessTtlSeconds { get; set; } = 900;

    public byte[] KeyBytes => System.Text.Encoding.UTF8.GetBytes(Secret);
}
