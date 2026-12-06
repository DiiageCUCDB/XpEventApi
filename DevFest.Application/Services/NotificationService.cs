using DevFest.Application.Common;
using DevFest.Application.Interfaces;
using DevFest.Application.Mappings;
using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using DevFest.Domain.Exceptions;
using DevFest.Firebase.Interfaces;
using DevFest.Firebase.Models;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.Extensions.Logging;

namespace DevFest.Application.Services;

public sealed class NotificationService(
    IDeviceTokenRepository devices,
    INotificationRepository notifications,
    IScheduledAnnouncementRepository scheduled,
    IPushQueue queue,
    IPushSender push,
    TimeProvider clock,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task RegisterDeviceAsync(Guid userId, RegisterDeviceRequest request, bool isOrganizer,
        CancellationToken ct = default)
    {
        await devices.UpsertAsync(new DeviceToken
        {
            Token = request.Token,
            UserId = userId,
            Platform = request.Platform,
            UpdatedAt = clock.GetUtcNow(),
            IsOrganizer = isOrganizer,
        }, ct);

        // The row is stored even if the topic subscription fails: devices are retried on the next login.
        try
        {
            await push.SubscribeToTopicAsync([request.Token], NotificationConstants.AnnouncementsTopic, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to subscribe device {Token} to announcements", request.Token);
        }
    }

    public Task UnregisterDeviceAsync(Guid userId, UnregisterDeviceRequest request, CancellationToken ct = default) =>
        devices.RemoveAsync(userId, request.Token, ct);

    public async Task<Guid> NotifyUserAsync(Guid userId, NotificationType type, string title, string body,
        Dictionary<string, string>? data = null, CancellationToken ct = default)
    {
        var notification = new UserNotification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            Data = data ?? [],
            CreatedAt = clock.GetUtcNow(),
        };

        await notifications.SaveAsync(notification, ct);

        var payload = new Dictionary<string, string>(notification.Data)
        {
            ["type"] = type.ToString(),
            ["notificationId"] = notification.Id.ToString(),
        };

        try
        {
            await queue.EnqueueAsync(PushJob.ToUser(userId, title, body, payload), ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to enqueue push for user {UserId}", userId);
        }

        return notification.Id;
    }

    public async Task SendAnnouncementAsync(string title, string body, Dictionary<string, string>? data = null,
        CancellationToken ct = default)
    {
        var payload = new Dictionary<string, string>(data ?? []) { ["type"] = "ANNOUNCEMENT" };
        await queue.EnqueueAsync(PushJob.ToTopic(NotificationConstants.AnnouncementsTopic, title, body, payload), ct);
        logger.LogInformation("Announcement queued on topic {Topic}", NotificationConstants.AnnouncementsTopic);
    }

    public async Task DeliverPushAsync(PushJob job, CancellationToken ct = default)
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

    public async Task<NotificationPageResponse> ListAsync(Guid userId, bool unreadOnly, int? limit,
        CancellationToken ct = default)
    {
        // Sequential on purpose: both queries share the request-scoped DbContext.
        var items = await notifications.ListForUserAsync(userId, unreadOnly, Math.Min(limit ?? 20, 100), ct);
        var unread = await notifications.CountUnreadAsync(userId, ct);
        return new NotificationPageResponse(unread, items.Select(n => n.ToResponse()).ToList());
    }

    public async Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default)
    {
        if (!await notifications.MarkReadAsync(userId, notificationId, clock.GetUtcNow(), ct))
            throw new NotificationNotFoundError();
    }

    public Task MarkAllReadAsync(Guid userId, CancellationToken ct = default) =>
        notifications.MarkAllReadAsync(userId, clock.GetUtcNow(), ct);

    public async Task<ScheduledAnnouncementResponse> ScheduleAnnouncementAsync(Guid createdBy,
        ScheduleAnnouncementRequest request, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Body))
            throw new InvalidScheduleError("Title and body are required");
        if (request.SendAt <= now) throw new InvalidScheduleError("The send time must be in the future");

        var announcement = new ScheduledAnnouncement
        {
            Id = Guid.NewGuid(),
            EventId = request.EventId,
            Title = request.Title.Trim(),
            Body = request.Body.Trim(),
            SendAt = request.SendAt,
            Status = ScheduledStatus.PENDING,
            CreatedBy = createdBy,
            CreatedAt = now,
        };

        await scheduled.SaveAsync(announcement, ct);
        return announcement.ToResponse();
    }

    public async Task<IReadOnlyList<ScheduledAnnouncementResponse>> ListScheduledAsync(Guid? eventId, int? limit,
        CancellationToken ct = default) =>
        (await scheduled.ListAsync(eventId, Math.Min(limit ?? 50, 100), ct)).Select(a => a.ToResponse()).ToList();

    public async Task CancelScheduledAsync(Guid id, CancellationToken ct = default)
    {
        var announcement = await scheduled.FindByIdAsync(id, ct) ?? throw new ScheduledAnnouncementNotFoundError();
        if (announcement.Status != ScheduledStatus.PENDING) throw new AnnouncementNotPendingError();

        announcement.Status = ScheduledStatus.CANCELLED;
        await scheduled.SaveAsync(announcement, ct);
    }
}
