using System.Security.Cryptography;
using DatabaseExtensions.Application.Modules.Identity;

namespace DatabaseExtensions.Infrastructure.Security;

/// <summary>PBKDF2-SHA256 with per-password salt, stored as <c>pbkdf2_sha256$iterations$salt$hash</c>.</summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 210_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const string Scheme = "pbkdf2_sha256";

    public Task<string> HashAsync(string password, CancellationToken ct = default)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return Task.FromResult($"{Scheme}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}");
    }

    public Task<bool> VerifyAsync(string password, string? storedHash, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(storedHash))
        {
            // Unknown user: burn the same CPU time so response timing does not reveal account existence.
            Rfc2898DeriveBytes.Pbkdf2(password, RandomNumberGenerator.GetBytes(SaltSize), Iterations,
                HashAlgorithmName.SHA256, KeySize);
            return Task.FromResult(false);
        }

        var parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != Scheme || !int.TryParse(parts[1], out var iterations))
            return Task.FromResult(false);

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return Task.FromResult(CryptographicOperations.FixedTimeEquals(expected, actual));
        }
        catch (FormatException)
        {
            return Task.FromResult(false);
        }
    }
}
