namespace DatabaseExtensions.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = "devfest-change-me-in-production-please-32-chars-min";
    public string Issuer { get; set; } = "devfest-api";
    public string Audience { get; set; } = "devfest-app";
    public int AccessTtlSeconds { get; set; } = 900;

    public byte[] KeyBytes => System.Text.Encoding.UTF8.GetBytes(Secret);
}
