using DevFest.Application.Modules.Events;
using DevFest.Domain.Modules.Events;
using DevFest.Infrastructure.Data;
using DevFest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DevFest.Infrastructure.Modules.Events;

public sealed class EventRepository(AppDbContext db) : IEventRepository
{
    public Task<EventEntity?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Events.FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<EventEntity>> FindAllAsync(bool publishedOnly, CancellationToken ct = default)
    {
        var query = db.Events.AsQueryable();
        if (publishedOnly) query = query.Where(e => e.Status == EventStatus.PUBLISHED);

        return await query
            .OrderBy(e => e.StartsAt)
            .ToListAsync(ct);
    }

    public async Task SaveAsync(EventEntity @event, CancellationToken ct = default)
    {
        db.AddIfDetached(@event);
        await db.SaveChangesAsync(ct);
    }
}
