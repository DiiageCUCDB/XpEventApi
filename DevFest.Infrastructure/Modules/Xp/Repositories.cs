using DatabaseExtensions.Application.Modules.Xp;
using DatabaseExtensions.Domain.Modules.Xp;
using DatabaseExtensions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DatabaseExtensions.Infrastructure.Modules.Xp;

public sealed class XpBarRepository(AppDbContext db) : IXpBarRepository
{
    public Task<XpBar?> FindByEventIdAsync(Guid eventId, CancellationToken ct = default) =>
        db.XpBars.FirstOrDefaultAsync(b => b.EventId == eventId, ct);

    public async Task UpsertAsync(XpBar bar, CancellationToken ct = default)
    {
        if (db.Entry(bar).State == EntityState.Detached)
        {
            var exists = await db.XpBars.AnyAsync(b => b.EventId == bar.EventId, ct);
            if (exists) db.XpBars.Update(bar);
            else db.XpBars.Add(bar);
        }

        await db.SaveChangesAsync(ct);
    }
}

public sealed class XpLedgerRepository(AppDbContext db) : IXpLedgerRepository
{
    public async Task<bool> AppendAsync(XpTransaction transaction, CancellationToken ct = default)
    {
        var exists = await db.XpTransactions.AnyAsync(
            t => t.SourceType == transaction.SourceType && t.SourceId == transaction.SourceId, ct);
        if (exists) return false;

        db.XpTransactions.Add(transaction);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task<int> TotalForUserAsync(Guid eventId, Guid userId, CancellationToken ct = default) =>
        db.XpTransactions
            .Where(t => t.EventId == eventId && t.UserId == userId)
            .SumAsync(t => t.Amount, ct);

    public async Task<IReadOnlyList<LeaderboardRow>> LeaderboardAsync(Guid eventId, int limit,
        CancellationToken ct = default)
    {
        var rows = await db.XpTransactions
            .Where(t => t.EventId == eventId)
            .GroupBy(t => t.UserId)
            .Select(g => new { UserId = g.Key, Total = g.Sum(t => t.Amount) })
            .OrderByDescending(row => row.Total)
            .Take(limit)
            .ToListAsync(ct);

        return rows.Select(row => new LeaderboardRow(row.UserId, row.Total)).ToList();
    }
}
