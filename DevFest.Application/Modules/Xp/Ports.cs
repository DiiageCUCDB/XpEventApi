using DatabaseExtensions.Domain.Modules.Xp;

namespace DatabaseExtensions.Application.Modules.Xp;

public interface IXpBarRepository
{
    Task<XpBar?> FindByEventIdAsync(Guid eventId, CancellationToken ct = default);
    Task UpsertAsync(XpBar bar, CancellationToken ct = default);
}

public sealed record LeaderboardRow(Guid UserId, int Total);

public interface IXpLedgerRepository
{
    /// <summary>False when the (event, user, source, sourceId) key is already present (idempotency).</summary>
    Task<bool> AppendAsync(XpTransaction transaction, CancellationToken ct = default);
    Task<int> TotalForUserAsync(Guid eventId, Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<LeaderboardRow>> LeaderboardAsync(Guid eventId, int limit, CancellationToken ct = default);
}
