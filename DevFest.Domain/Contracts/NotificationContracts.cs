using System.ComponentModel.DataAnnotations;
using DatabaseExtensions.Application.Modules.Notifications;
using DatabaseExtensions.Domain.Modules.Notifications;

namespace DatabaseExtensions.Api.Contracts;

public sealed record RegisterDeviceRequest(
    [Required, MinLength(20), MaxLength(4096)] string Token,
    [Required, EnumDataType(typeof(DevicePlatform))] DevicePlatform Platform);

public sealed record UnregisterDeviceRequest(
    [Required, MinLength(20), MaxLength(4096)] string Token);

public sealed record AnnouncementRequest(
    [Required, MinLength(1), MaxLength(100)] string Title,
    [Required, MinLength(1), MaxLength(500)] string Body);

public sealed record NotificationResponse(
    Guid Id,
    Guid UserId,
    string Type,
    string Title,
    string Body,
    IReadOnlyDictionary<string, string> Data,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt)
{
    public static NotificationResponse From(UserNotification notification) => new(
        notification.Id, notification.UserId, notification.Type.ToString(), notification.Title,
        notification.Body, notification.Data, notification.CreatedAt, notification.ReadAt);
}

public sealed record NotificationPageResponse(int UnreadCount, IReadOnlyList<NotificationResponse> Items)
{
    public static NotificationPageResponse From(NotificationPage page) => new(
        page.UnreadCount, page.Items.Select(NotificationResponse.From).ToList());
}