using DatabaseExtensions.Domain.Common;

namespace DatabaseExtensions.Domain.Modules.Notifications;

public enum DevicePlatform
{
    ANDROID,
    IOS,
    WEB,
}

public enum NotificationType
{
    XP_AWARDED,
    SUBMISSION_REJECTED,
    EVENT_PUBLISHED,
    ANNOUNCEMENT,
    DEADLINE_REMINDER,
}

public enum ScheduledStatus
{
    PENDING,
    SENT,
    SKIPPED,
    CANCELLED,
}

public static class NotificationsConstants
{
    /// <summary>Every device is subscribed to this FCM topic, for organizer broadcasts.</summary>
    public const string AnnouncementsTopic = "announcements";
}

public sealed class NotificationNotFoundError()
    : DomainError(DomainErrorKind.NotFound, "Notification not found");

public sealed class InvalidScheduleError(string message)
    : DomainError(DomainErrorKind.Invalid, message);

public sealed class ScheduledAnnouncementNotFoundError()
    : DomainError(DomainErrorKind.NotFound, "Scheduled announcement not found");

public sealed class AnnouncementNotPendingError()
    : DomainError(DomainErrorKind.Conflict, "This announcement was already sent, skipped or cancelled");

public sealed class DeviceToken
{
    public string Token { get; private set; } = null!;
    public Guid UserId { get; private set; }
    public DevicePlatform Platform { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public bool IsOrganizer { get; private set; }

    private DeviceToken() { }

    public DeviceToken(string token, Guid userId, DevicePlatform platform, DateTimeOffset updatedAt, bool isOrganizer = false)
    {
        Token = token;
        UserId = userId;
        Platform = platform;
        UpdatedAt = updatedAt;
        IsOrganizer = isOrganizer;
    }

    public static DeviceToken Reconstitute(string token, Guid userId, DevicePlatform platform,
        DateTimeOffset updatedAt, bool isOrganizer) =>
        new(token, userId, platform, updatedAt, isOrganizer);
}

public sealed class UserNotification
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public Dictionary<string, string> Data { get; private set; } = [];
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    private UserNotification() { }

    public static UserNotification Create(Guid id, Guid userId, NotificationType type, string title,
        string body, Dictionary<string, string>? data, DateTimeOffset now) =>
        new()
        {
            Id = id,
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            Data = data ?? [],
            CreatedAt = now,
        };

    public static UserNotification Reconstitute(Guid id, Guid userId, NotificationType type, string title,
        string body, Dictionary<string, string> data, DateTimeOffset createdAt, DateTimeOffset? readAt) =>
        new()
        {
            Id = id,
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            Data = data,
            CreatedAt = createdAt,
            ReadAt = readAt,
        };
}

public sealed class ScheduledAnnouncement
{
    public Guid Id { get; private set; }
    public Guid? EventId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public DateTimeOffset SendAt { get; private set; }
    public ScheduledStatus Status { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    private ScheduledAnnouncement() { }

    public static ScheduledAnnouncement Reconstitute(Guid id, Guid? eventId, string title, string body,
        DateTimeOffset sendAt, ScheduledStatus status, Guid createdBy, DateTimeOffset createdAt, DateTimeOffset? sentAt) =>
        new()
        {
            Id = id,
            EventId = eventId,
            Title = title,
            Body = body,
            SendAt = sendAt,
            Status = status,
            CreatedBy = createdBy,
            CreatedAt = createdAt,
            SentAt = sentAt,
        };

    public static ScheduledAnnouncement Create(Guid id, Guid? eventId, string title, string body,
        DateTimeOffset sendAt, Guid createdBy, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body))
            throw new InvalidScheduleError("Title and body are required");
        if (sendAt <= now)
            throw new InvalidScheduleError("The send time must be in the future");

        return new ScheduledAnnouncement
        {
            Id = id,
            EventId = eventId,
            Title = title.Trim(),
            Body = body.Trim(),
            SendAt = sendAt,
            Status = ScheduledStatus.PENDING,
            CreatedBy = createdBy,
            CreatedAt = now,
        };
    }

    public bool IsStale(DateTimeOffset now, int maxLatenessMinutes) =>
        now - SendAt > TimeSpan.FromMinutes(maxLatenessMinutes);

    public void MarkSent(DateTimeOffset now)
    {
        Status = ScheduledStatus.SENT;
        SentAt = now;
    }

    public void MarkSkipped() => Status = ScheduledStatus.SKIPPED;

    public void Cancel()
    {
        if (Status != ScheduledStatus.PENDING) throw new AnnouncementNotPendingError();
        Status = ScheduledStatus.CANCELLED;
    }
}

public static class RemainingTime
{
    /// <summary>"3 h" / "45 min" in French, for reminder texts.</summary>
    public static string Format(TimeSpan remaining)
    {
        var minutes = Math.Max(1, (int)Math.Round(remaining.TotalMinutes));
        if (minutes >= 120) return $"{Math.Round(minutes / 60.0, MidpointRounding.AwayFromZero)} h";
        return $"{minutes} min";
    }
}
