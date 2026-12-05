using DatabaseExtensions.Application.Common;
using DatabaseExtensions.Domain.Common;
using DatabaseExtensions.Domain.Modules.Xp;

namespace DatabaseExtensions.Application.Modules.Xp;

public sealed record AwardXpCommand(Guid EventId, Guid UserId, int Amount, string Reason, XpSourceType SourceType,
    Guid SourceId, Guid? AwardedBy = null, DateTimeOffset? Now = null);

public sealed record AwardXpResult(bool Awarded, int Total);

public sealed class AwardXp(IXpLedgerRepository ledger, IEventPublisher events)
{
    /// <summary>Idempotent: a duplicate source only recomputes the total, it never re-publishes <c>xp.awarded</c>.</summary>
    public async Task<AwardXpResult> ExecuteAsync(AwardXpCommand input, CancellationToken ct = default)
    {
        var now = input.Now ?? DateTimeOffset.UtcNow;
        var transaction = XpTransaction.Create(Guid.NewGuid(), input.UserId, input.EventId, input.Amount,
            input.Reason, input.SourceType, input.SourceId, input.AwardedBy, now);

        var appended = await ledger.AppendAsync(transaction, ct);
        var total = await ledger.TotalForUserAsync(input.EventId, input.UserId, ct);

        if (appended)
            await events.PublishAsync(
                new DomainEvent[] { new XpAwarded(input.UserId, input.EventId, input.Amount, input.Reason, total, now) }, ct);

        return new AwardXpResult(appended, total);
    }
}

public sealed record GetXpProgressQuery(Guid EventId, Guid UserId);

public sealed record XpProgressView(Guid EventId, string Title, int Total, int Target, int Percent, bool Unlocked);

public sealed class GetXpProgress(IXpBarRepository bars, IXpLedgerRepository ledger)
{
    public async Task<XpProgressView> ExecuteAsync(GetXpProgressQuery input, CancellationToken ct = default)
    {
        var bar = await bars.FindByEventIdAsync(input.EventId, ct) ?? throw new XpBarNotFoundError(input.EventId);
        var total = await ledger.TotalForUserAsync(input.EventId, input.UserId, ct);
        var progress = bar.Progress(total);
        return new XpProgressView(bar.EventId, bar.Title, total, bar.Target, progress.Percent, progress.Unlocked);
    }
}

public sealed record UpsertXpBarCommand(Guid EventId, string Title, int Target);

public sealed class UpsertXpBar(IXpBarRepository bars)
{
    public async Task<XpBar> ExecuteAsync(UpsertXpBarCommand input, CancellationToken ct = default)
    {
        var bar = await bars.FindByEventIdAsync(input.EventId, ct);
        if (bar is null)
        {
            bar = new XpBar(input.EventId, input.Title, input.Target);
        }
        else
        {
            bar.ChangeTarget(input.Target);
        }

        await bars.UpsertAsync(bar, ct);
        return bar;
    }
}

public sealed record LeaderboardEntry(int Rank, Guid UserId, int Total);

public sealed record GetLeaderboardQuery(Guid EventId, int? Limit);

public sealed class GetLeaderboard(IXpLedgerRepository ledger)
{
    public async Task<IReadOnlyList<LeaderboardEntry>> ExecuteAsync(GetLeaderboardQuery input, CancellationToken ct = default)
    {
        var rows = await ledger.LeaderboardAsync(input.EventId, Math.Min(input.Limit ?? 10, 100), ct);
        return rows.Select((row, index) => new LeaderboardEntry(index + 1, row.UserId, row.Total)).ToList();
    }
}
