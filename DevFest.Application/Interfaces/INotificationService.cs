using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using DevFest.Firebase.Models;

namespace DevFest.Application.Interfaces;

public interface INotificationService
{
    Task RegisterDeviceAsync(Guid userId, RegisterDeviceRequest request, bool isOrganizer, CancellationToken ct = default);
    Task UnregisterDeviceAsync(Guid userId, UnregisterDeviceRequest request, CancellationToken ct = default);

    /// <summary>Always persists the in-app notification; the push is best effort (queued).</summary>
    Task<Guid> NotifyUserAsync(Guid userId, NotificationType type, string title, string body,
        Dictionary<string, string>? data = null, CancellationToken ct = default);

    /// <summary>Queues a push to every device subscribed to the announcements topic.</summary>
    Task SendAnnouncementAsync(string title, string body, Dictionary<string, string>? data = null,
        CancellationToken ct = default);

    /// <summary>Called by the push worker: sends a queued job through the provider.</summary>
    Task DeliverPushAsync(PushJob job, CancellationToken ct = default);

    Task<NotificationPageResponse> ListAsync(Guid userId, bool unreadOnly, int? limit, CancellationToken ct = default);
    Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default);
    Task MarkAllReadAsync(Guid userId, CancellationToken ct = default);

    Task<ScheduledAnnouncementResponse> ScheduleAnnouncementAsync(Guid createdBy, ScheduleAnnouncementRequest request,
        CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledAnnouncementResponse>> ListScheduledAsync(Guid? eventId, int? limit,
        CancellationToken ct = default);
    Task CancelScheduledAsync(Guid id, CancellationToken ct = default);
}
