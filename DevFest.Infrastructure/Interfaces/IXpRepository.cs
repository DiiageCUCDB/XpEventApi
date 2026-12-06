using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

public sealed record LeaderboardRow(Guid UserId, int Total);

public interface IXpRepository
{
    Task<XpBar?> FindBarAsync(Guid eventId, CancellationToken ct = default);
    Task SaveBarAsync(XpBar bar, CancellationToken ct = default);

    /// <summary>False when the (source type, source id) pair is already present (idempotency).</summary>
    Task<bool> AppendAsync(XpTransaction transaction, CancellationToken ct = default);
    Task<int> TotalForUserAsync(Guid eventId, Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<LeaderboardRow>> LeaderboardAsync(Guid eventId, int limit, CancellationToken ct = default);
}
