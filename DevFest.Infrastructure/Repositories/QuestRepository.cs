using DevFest.Domain.Enums;
using DevFest.Infrastructure.Data;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DevFest.Infrastructure.Repositories;

public sealed class QuestRepository(AppDbContext db) : IQuestRepository
{
    public Task<Quest?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Quests.FirstOrDefaultAsync(q => q.Id == id, ct);

    public async Task<IReadOnlyList<Quest>> ListByEventAsync(Guid eventId, CancellationToken ct = default) =>
        await db.Quests.Where(q => q.EventId == eventId).OrderBy(q => q.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Quest>> ListDueAsync(DateTimeOffset from, DateTimeOffset to,
        CancellationToken ct = default) =>
        await db.Quests
            .Where(q => q.Deadline != null && q.Deadline > from && q.Deadline <= to)
            .Where(q => db.Events.Any(e => e.Id == q.EventId && e.Status == EventStatus.PUBLISHED))
            .OrderBy(q => q.Deadline)
            .ToListAsync(ct);

    public async Task SaveAsync(Quest quest, CancellationToken ct = default)
    {
        db.AddIfDetached(quest);
        await db.SaveChangesAsync(ct);
    }
}
