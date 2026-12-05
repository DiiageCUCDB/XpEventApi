using DatabaseExtensions.Domain.Modules.Notifications;

namespace DatabaseExtensions.Application.Modules.Notifications;

public sealed record PushMessage(string Title, string Body, Dictionary<string, string> Data);

public enum PushJobKind
{
    User,
    Topic,
}

public sealed record PushJob(PushJobKind Kind, Guid? UserId, string? Topic, string Title, string Body,
    Dictionary<string, string> Data)
{
    public static PushJob ToUser(Guid userId, string title, string body, Dictionary<string, string> data) =>
        new(PushJobKind.User, userId, null, title, body, data);

    public static PushJob ToTopic(string topic, string title, string body, Dictionary<string, string> data) =>
        new(PushJobKind.Topic, null, topic, title, body, data);
}

/// <summary>Enqueue a push job: the HTTP request must not wait for the provider (Firebase…).</summary>
public interface IPushQueue
{
    Task EnqueueAsync(PushJob job, CancellationToken ct = default);
}

public interface IPushSender
{
    /// <summary>Returns the tokens the provider reported as invalid (safe to forget).</summary>
    Task<IReadOnlyList<string>> SendToTokensAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct = default);
    Task SendToTopicAsync(string topic, PushMessage message, CancellationToken ct = default);
    Task SubscribeToTopicAsync(IReadOnlyList<string> tokens, string topic, CancellationToken ct = default);
}

public interface IDeviceTokenRepository
{
    Task UpsertAsync(DeviceToken device, CancellationToken ct = default);
    Task<IReadOnlyList<DeviceToken>> FindByUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> ListStudentUserIdsAsync(CancellationToken ct = default);
    Task RemoveAsync(Guid userId, string token, CancellationToken ct = default);
    Task RemoveTokensAsync(IReadOnlyCollection<string> tokens, CancellationToken ct = default);
}

public interface INotificationRepository
{
    Task SaveAsync(UserNotification notification, CancellationToken ct = default);
    Task<IReadOnlyList<UserNotification>> ListForUserAsync(Guid userId, bool unreadOnly, int limit, CancellationToken ct = default);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken ct = default);
    Task<bool> MarkReadAsync(Guid userId, Guid id, DateTimeOffset now, CancellationToken ct = default);
    Task MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken ct = default);
}

/// <summary>At-most-once claim on a reminder slot. <c>Release</c> gives it back if the push failed.</summary>
public interface IReminderLedger
{
    Task<bool> ClaimAsync(string key, DateTimeOffset now, CancellationToken ct = default);
    Task ReleaseAsync(string key, CancellationToken ct = default);
}

public interface IScheduledAnnouncementRepository
{
    Task SaveAsync(ScheduledAnnouncement announcement, CancellationToken ct = default);
    Task<ScheduledAnnouncement?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledAnnouncement>> ListAsync(Guid? eventId, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledAnnouncement>> FindDueAsync(DateTimeOffset now, int limit, CancellationToken ct = default);
    Task<bool> ClaimAsync(Guid id, ScheduledStatus status, DateTimeOffset now, CancellationToken ct = default);
    Task ReleaseAsync(Guid id, CancellationToken ct = default);
}

public sealed record DueQuest(Guid QuestId, Guid EventId, string Title, DateTimeOffset Deadline);

/// <summary>Read side of quests owned by the quests module.</summary>
public interface IDeadlineSource
{
    Task<IReadOnlyList<DueQuest>> QuestsWithDeadlineBetweenAsync(DateTimeOffset from, DateTimeOffset to,
        CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> UserIdsWithActiveSubmissionAsync(Guid questId, CancellationToken ct = default);
}

public sealed record ReminderConfig(IReadOnlyList<int> DeadlineOffsetsHours, int MaxLatenessMinutes);
