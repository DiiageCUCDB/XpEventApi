using DevFest.Domain.Enums;
using DevFest.Infrastructure.Data;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DevFest.Infrastructure.Repositories;

public sealed class EventRepository(AppDbContext db) : IEventRepository
{
    public Task<Event?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Events.FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<Event>> FindAllAsync(bool publishedOnly, CancellationToken ct = default)
    {
        var query = db.Events.AsQueryable();
        if (publishedOnly) query = query.Where(e => e.Status == EventStatus.PUBLISHED);

        return await query.OrderBy(e => e.StartsAt).ToListAsync(ct);
    }

    public async Task SaveAsync(Event @event, CancellationToken ct = default)
    {
        db.AddIfDetached(@event);
        await db.SaveChangesAsync(ct);
    }
}
