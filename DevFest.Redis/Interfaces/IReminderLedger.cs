namespace DevFest.Redis.Interfaces;

/// <summary>At-most-once claim on a reminder slot. <c>Release</c> gives it back if the push failed.</summary>
public interface IReminderLedger
{
    Task<bool> ClaimAsync(string key, DateTimeOffset now, CancellationToken ct = default);
    Task ReleaseAsync(string key, CancellationToken ct = default);
}
