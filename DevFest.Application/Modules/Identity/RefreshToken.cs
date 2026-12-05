using System.Security.Cryptography;
using System.Text;

namespace DatabaseExtensions.Application.Modules.Identity;

/// <summary>Refresh tokens are opaque random strings; only their SHA-256 is stored.</summary>
public static class RefreshToken
{
    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    public static (string Token, string Hash) New()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return (token, Hash(token));
    }
}
