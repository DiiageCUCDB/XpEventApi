using DevFest.Domain.Enums;
using DevFest.Infrastructure.Data;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DevFest.Infrastructure.Repositories;

public sealed class NotificationRepository(AppDbContext db) : INotificationRepository
{
    public async Task SaveAsync(UserNotification notification, CancellationToken ct = default)
    {
        db.AddIfDetached(notification);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<UserNotification>> ListForUserAsync(Guid userId, bool unreadOnly, int limit,
        CancellationToken ct = default)
    {
        var query = db.Notifications.Where(n => n.UserId == userId);
        if (unreadOnly) query = query.Where(n => n.ReadAt == null);

        return await query.OrderByDescending(n => n.CreatedAt).Take(limit).ToListAsync(ct);
    }

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken ct = default) =>
        db.Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, ct);

    public async Task<bool> MarkReadAsync(Guid userId, Guid id, DateTimeOffset now, CancellationToken ct = default)
    {
        var updated = await db.Notifications
            .Where(n => n.Id == id && n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.ReadAt, now), ct);
        return updated > 0;
    }

    public Task MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken ct = default) =>
        db.Notifications
            .Where(n => n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.ReadAt, now), ct);
}
