namespace DevFest.Infrastructure.Interfaces;

public interface IPasswordHasher
{
    Task<string> HashAsync(string password, CancellationToken ct = default);

    /// <summary><paramref name="storedHash"/> may be null (unknown user): still spends the same time, then returns false.</summary>
    Task<bool> VerifyAsync(string password, string? storedHash, CancellationToken ct = default);
}
