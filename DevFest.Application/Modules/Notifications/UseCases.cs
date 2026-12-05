using DatabaseExtensions.Domain.Modules.Notifications;
using Microsoft.Extensions.Logging;

namespace DatabaseExtensions.Application.Modules.Notifications;

public sealed record RegisterDeviceCommand(Guid UserId, string Token, DevicePlatform Platform, bool IsOrganizer,
    DateTimeOffset? Now = null);

public sealed class RegisterDevice(
    IDeviceTokenRepository devices,
    IPushSender push,
    ILogger<RegisterDevice> logger)
{
    public async Task ExecuteAsync(RegisterDeviceCommand input, CancellationToken ct = default)
    {
        var now = input.Now ?? DateTimeOffset.UtcNow;
        await devices.UpsertAsync(DeviceToken.Reconstitute(input.Token, input.UserId, input.Platform, now, input.IsOrganizer), ct);

        // The row is stored even if the topic subscription fails: devices are retried on the next login.
        try
        {
            await push.SubscribeToTopicAsync([input.Token], NotificationsConstants.AnnouncementsTopic, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to subscribe device {Token} to announcements", input.Token);
        }
    }
}

public sealed record UnregisterDeviceCommand(Guid UserId, string Token);

public sealed class UnregisterDevice(IDeviceTokenRepository devices)
{
    public Task ExecuteAsync(UnregisterDeviceCommand input, CancellationToken ct = default) =>
        devices.RemoveAsync(input.UserId, input.Token, ct);
}

public sealed record NotifyUserCommand(Guid UserId, NotificationType Type, string Title, string Body,
    Dictionary<string, string>? Data = null, DateTimeOffset? Now = null);

public sealed class NotifyUser(
    INotificationRepository notifications,
    IPushQueue queue,
    ILogger<NotifyUser> logger)
{
    /// <summary>Always persists the in-app notification; the push is best effort (queued).</summary>
    public async Task<Guid> ExecuteAsync(NotifyUserCommand input, CancellationToken ct = default)
    {
        var notification = UserNotification.Create(Guid.NewGuid(), input.UserId, input.Type, input.Title,
            input.Body, input.Data, input.Now ?? DateTimeOffset.UtcNow);

        await notifications.SaveAsync(notification, ct);

        var data = new Dictionary<string, string>(notification.Data)
        {
            ["type"] = notification.Type.ToString(),
            ["notificationId"] = notification.Id.ToString(),
        };

        try
        {
            await queue.EnqueueAsync(PushJob.ToUser(notification.UserId, notification.Title, notification.Body, data), ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to enqueue push for user {UserId}", notification.UserId);
        }

        return notification.Id;
    }
}

public sealed class DeliverPush(
    IDeviceTokenRepository devices,
    IPushSender push,
    ILogger<DeliverPush> logger)
{
    public async Task ExecuteAsync(PushJob job, CancellationToken ct = default)
    {
        logger.LogInformation("Push {Kind} queued for {Target}", job.Kind, (object?)job.UserId ?? job.Topic);

        if (job.Kind == PushJobKind.Topic)
        {
            if (job.Topic is not null)
                await push.SendToTopicAsync(job.Topic, new PushMessage(job.Title, job.Body, job.Data), ct);
            return;
        }

        if (job.UserId is null) return;
        var tokens = (await devices.FindByUserAsync(job.UserId.Value, ct)).Select(d => d.Token).ToList();
        if (tokens.Count == 0) return;

        var invalid = await push.SendToTokensAsync(tokens, new PushMessage(job.Title, job.Body, job.Data), ct);
        if (invalid.Count > 0) await devices.RemoveTokensAsync(invalid, ct);
    }
}

public sealed record SendAnnouncementCommand(string Title, string Body, Dictionary<string, string>? Data = null);

public sealed class SendAnnouncement(IPushQueue queue, ILogger<SendAnnouncement> logger)
{
    public async Task ExecuteAsync(SendAnnouncementCommand input, CancellationToken ct = default)
    {
        var data = new Dictionary<string, string>(input.Data ?? []) { ["type"] = "ANNOUNCEMENT" };
        await queue.EnqueueAsync(
            PushJob.ToTopic(NotificationsConstants.AnnouncementsTopic, input.Title, input.Body, data), ct);
        logger.LogInformation("Announcement queued on topic {Topic}", NotificationsConstants.AnnouncementsTopic);
    }
}

public sealed record ListNotificationsQuery(Guid UserId, bool UnreadOnly, int? Limit);

public sealed record NotificationPage(int UnreadCount, IReadOnlyList<UserNotification> Items);

public sealed class ListNotifications(INotificationRepository notifications)
{
    public async Task<NotificationPage> ExecuteAsync(ListNotificationsQuery input, CancellationToken ct = default)
    {
        // Sequential on purpose: both queries share the request-scoped DbContext.
        var items = await notifications.ListForUserAsync(input.UserId, input.UnreadOnly,
            Math.Min(input.Limit ?? 20, 100), ct);
        var unread = await notifications.CountUnreadAsync(input.UserId, ct);
        return new NotificationPage(unread, items);
    }
}

public sealed record MarkNotificationReadCommand(Guid UserId, Guid NotificationId, DateTimeOffset? Now = null);

public sealed class MarkNotificationRead(INotificationRepository notifications)
{
    public async Task ExecuteAsync(MarkNotificationReadCommand input, CancellationToken ct = default)
    {
        if (!await notifications.MarkReadAsync(input.UserId, input.NotificationId,
                input.Now ?? DateTimeOffset.UtcNow, ct))
            throw new NotificationNotFoundError();
    }
}

public sealed record MarkAllNotificationsReadCommand(Guid UserId, DateTimeOffset? Now = null);

public sealed class MarkAllNotificationsRead(INotificationRepository notifications)
{
    public Task ExecuteAsync(MarkAllNotificationsReadCommand input, CancellationToken ct = default) =>
        notifications.MarkAllReadAsync(input.UserId, input.Now ?? DateTimeOffset.UtcNow, ct);
}

public sealed record ScheduleAnnouncementCommand(Guid CreatedBy, Guid? EventId, string Title, string Body,
    DateTimeOffset SendAt, DateTimeOffset? Now = null);

public sealed class ScheduleAnnouncement(IScheduledAnnouncementRepository announcements)
{
    public async Task<ScheduledAnnouncement> ExecuteAsync(ScheduleAnnouncementCommand input,
        CancellationToken ct = default)
    {
        var announcement = ScheduledAnnouncement.Create(Guid.NewGuid(), input.EventId, input.Title, input.Body,
            input.SendAt, input.CreatedBy, input.Now ?? DateTimeOffset.UtcNow);
        await announcements.SaveAsync(announcement, ct);
        return announcement;
    }
}

public sealed record ListScheduledAnnouncementsQuery(Guid? EventId, int? Limit);

public sealed class ListScheduledAnnouncements(IScheduledAnnouncementRepository announcements)
{
    public Task<IReadOnlyList<ScheduledAnnouncement>> ExecuteAsync(ListScheduledAnnouncementsQuery input,
        CancellationToken ct = default) =>
        announcements.ListAsync(input.EventId, Math.Min(input.Limit ?? 50, 100), ct);
}

public sealed record CancelScheduledAnnouncementCommand(Guid Id);

public sealed class CancelScheduledAnnouncement(IScheduledAnnouncementRepository announcements)
{
    public async Task ExecuteAsync(CancelScheduledAnnouncementCommand input, CancellationToken ct = default)
    {
        var announcement = await announcements.FindByIdAsync(input.Id, ct)
            ?? throw new ScheduledAnnouncementNotFoundError();
        announcement.Cancel();
        await announcements.SaveAsync(announcement, ct);
    }
}

public sealed class DispatchDueAnnouncements(
    IScheduledAnnouncementRepository announcements,
    IPushQueue queue,
    ReminderConfig config,
    TimeProvider clock,
    ILogger<DispatchDueAnnouncements> logger)
{
    /// <summary>Sends PENDING announcements whose time has come; skips ones that are too late.</summary>
    public async Task<int> ExecuteAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var due = await announcements.FindDueAsync(now, 50);
        var sent = 0;

        foreach (var announcement in due)
        {
            if (announcement.IsStale(now, config.MaxLatenessMinutes))
            {
                if (await announcements.ClaimAsync(announcement.Id, ScheduledStatus.SKIPPED, now, ct))
                    logger.LogWarning("Skipped stale announcement {Id}", announcement.Id);
                continue;
            }

            if (!await announcements.ClaimAsync(announcement.Id, ScheduledStatus.SENT, now, ct)) continue;

            try
            {
                var data = new Dictionary<string, string> { ["type"] = "ANNOUNCEMENT" };
                if (announcement.EventId is { } eventId) data["eventId"] = eventId.ToString();

                await queue.EnqueueAsync(
                    PushJob.ToTopic(NotificationsConstants.AnnouncementsTopic, announcement.Title,
                        announcement.Body, data), ct);
                announcement.MarkSent(now);
                sent++;
            }
            catch (Exception ex)
            {
                await announcements.ReleaseAsync(announcement.Id, ct);
                logger.LogError(ex, "Failed to dispatch announcement {Id}", announcement.Id);
            }
        }

        return sent;
    }
}

public sealed class SendDeadlineReminders(
    IDeadlineSource deadlines,
    IDeviceTokenRepository devices,
    IReminderLedger reminders,
    NotifyUser notify,
    ReminderConfig config,
    TimeProvider clock,
    ILogger<SendDeadlineReminders> logger)
{
    /// <summary>
    /// One reminder per (quest, user, threshold): the closest configured threshold
    /// (e.g. 48 h then 24 h) wins, so a quest never spams users.
    /// </summary>
    public async Task<int> ExecuteAsync(CancellationToken ct = default)
    {
        var offsets = config.DeadlineOffsetsHours.Order().ToList();
        if (offsets.Count == 0) return 0;

        var now = clock.GetUtcNow();
        var quests = await deadlines.QuestsWithDeadlineBetweenAsync(now, now.AddHours(offsets[^1]), ct);
        var students = await devices.ListStudentUserIdsAsync(ct);
        var sent = 0;

        foreach (var quest in quests)
        {
            var remainingHours = (quest.Deadline - now).TotalHours;
            if (remainingHours <= 0) continue;

            int? threshold = offsets.Cast<int?>().FirstOrDefault(o => o >= remainingHours);
            if (threshold is null) continue;

            var submitted = (await deadlines.UserIdsWithActiveSubmissionAsync(quest.QuestId, ct)).ToHashSet();
            foreach (var userId in students.Where(id => !submitted.Contains(id)))
            {
                var key = $"deadline:{quest.QuestId}:{threshold}h:{userId}";
                if (!await reminders.ClaimAsync(key, now, ct)) continue;

                try
                {
                    await notify.ExecuteAsync(new NotifyUserCommand(userId, NotificationType.DEADLINE_REMINDER,
                        "Deadline proche",
                        $"« {quest.Title} » est à rendre dans {RemainingTime.Format(quest.Deadline - now)}.",
                        new Dictionary<string, string>
                        {
                            ["eventId"] = quest.EventId.ToString(),
                            ["questId"] = quest.QuestId.ToString(),
                        }), ct);
                    sent++;
                }
                catch (Exception ex)
                {
                    await reminders.ReleaseAsync(key, ct);
                    logger.LogError(ex, "Reminder failed for quest {QuestId} / user {UserId}", quest.QuestId, userId);
                }
            }
        }

        return sent;
    }
}

public sealed class RunReminderTick(
    DispatchDueAnnouncements dispatch,
    SendDeadlineReminders reminders,
    ILogger<RunReminderTick> logger)
{
    /// <summary>A failure in one tick must not kill the scheduler loop.</summary>
    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        try
        {
            var announcements = await dispatch.ExecuteAsync(ct);
            var remindersSent = await reminders.ExecuteAsync(ct);
            if (announcements > 0 || remindersSent > 0)
                logger.LogInformation("Reminder tick: {Announcements} announcements, {Reminders} reminders",
                    announcements, remindersSent);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Reminder tick failed");
        }
    }
}
