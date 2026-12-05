using DatabaseExtensions.Application.Modules.Notifications;
using DatabaseExtensions.Application.Modules.Quests;
using DatabaseExtensions.Domain.Modules.Notifications;
using DatabaseExtensions.Infrastructure.Data;
using DevFest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using DueQuest = DatabaseExtensions.Application.Modules.Notifications.DueQuest;
using NotifDueQuest = DatabaseExtensions.Application.Modules.Notifications.DueQuest;

namespace DatabaseExtensions.Infrastructure.Modules.Notifications;

public sealed class DeviceTokenRepository(AppDbContext db) : IDeviceTokenRepository
{
    public async Task UpsertAsync(DeviceToken device, CancellationToken ct = default)
    {
        var updated = await db.DeviceTokens
            .Where(d => d.Token == device.Token)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(d => d.UserId, device.UserId)
                .SetProperty(d => d.Platform, device.Platform)
                .SetProperty(d => d.UpdatedAt, device.UpdatedAt)
                .SetProperty(d => d.IsOrganizer, device.IsOrganizer), ct);

        if (updated == 0)
        {
            db.DeviceTokens.Add(device);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<IReadOnlyList<DeviceToken>> FindByUserAsync(Guid userId, CancellationToken ct = default) =>
        await db.DeviceTokens.Where(d => d.UserId == userId).ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> ListStudentUserIdsAsync(CancellationToken ct = default) =>
        await db.DeviceTokens
            .Where(d => !d.IsOrganizer)
            .Select(d => d.UserId)
            .Distinct()
            .ToListAsync(ct);

    public Task RemoveAsync(Guid userId, string token, CancellationToken ct = default) =>
        db.DeviceTokens.Where(d => d.UserId == userId && d.Token == token).ExecuteDeleteAsync(ct);

    public Task RemoveTokensAsync(IReadOnlyCollection<string> tokens, CancellationToken ct = default) =>
        db.DeviceTokens.Where(d => tokens.Contains(d.Token)).ExecuteDeleteAsync(ct);
}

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

public sealed class DeadlineSource(FindQuestsDueSoon due, FindActiveSubmitters submitters) : IDeadlineSource
{
    public async Task<IReadOnlyList<DueQuest>> QuestsWithDeadlineBetweenAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var quests = await due.ExecuteAsync(new FindQuestsDueSoonQuery(from, to), ct);
        return quests
            .Select(q => new DueQuest(q.QuestId, q.EventId, q.Title, q.Deadline))
            .ToList();
    }

    public Task<IReadOnlyList<Guid>> UserIdsWithActiveSubmissionAsync(Guid questId, CancellationToken ct = default) =>
        submitters.ExecuteAsync(questId, ct);
}
