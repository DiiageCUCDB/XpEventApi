using DevFest.Domain.Enums;
using DevFest.Infrastructure.Data;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DevFest.Infrastructure.Repositories;

public sealed class ScheduledAnnouncementRepository(AppDbContext db) : IScheduledAnnouncementRepository
{
    public async Task SaveAsync(ScheduledAnnouncement announcement, CancellationToken ct = default)
    {
        db.AddIfDetached(announcement);
        await db.SaveChangesAsync(ct);
    }

    public Task<ScheduledAnnouncement?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.ScheduledAnnouncements.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<ScheduledAnnouncement>> ListAsync(Guid? eventId, int limit,
        CancellationToken ct = default)
    {
        var query = db.ScheduledAnnouncements.AsQueryable();
        if (eventId is { } id) query = query.Where(a => a.EventId == id);

        return await query.OrderByDescending(a => a.SendAt).Take(limit).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ScheduledAnnouncement>> FindDueAsync(DateTimeOffset now, int limit,
        CancellationToken ct = default) =>
        await db.ScheduledAnnouncements
            .Where(a => a.Status == ScheduledStatus.PENDING && a.SendAt <= now)
            .OrderBy(a => a.SendAt)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<bool> ClaimAsync(Guid id, ScheduledStatus status, DateTimeOffset now,
        CancellationToken ct = default)
    {
        var updated = await db.ScheduledAnnouncements
            .Where(a => a.Id == id && a.Status == ScheduledStatus.PENDING)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, status)
                .SetProperty(a => a.SentAt, a => status == ScheduledStatus.SENT ? now : a.SentAt), ct);
        return updated > 0;
    }

    public Task ReleaseAsync(Guid id, CancellationToken ct = default) =>
        db.ScheduledAnnouncements
            .Where(a => a.Id == id && a.Status == ScheduledStatus.SENT)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, ScheduledStatus.PENDING)
                .SetProperty(a => a.SentAt, (DateTimeOffset?)null), ct);
}
