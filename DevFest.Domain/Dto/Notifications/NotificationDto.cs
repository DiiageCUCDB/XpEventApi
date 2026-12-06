using System.ComponentModel.DataAnnotations;
using DevFest.Domain.Enums;

namespace DevFest.Domain.Dto;

public sealed record RegisterDeviceRequest(
    [Required, MinLength(20), MaxLength(4096)] string Token,
    [Required, EnumDataType(typeof(DevicePlatform))] DevicePlatform Platform);

public sealed record UnregisterDeviceRequest(
    [Required, MinLength(20), MaxLength(4096)] string Token);

public sealed record AnnouncementRequest(
    [Required, MinLength(1), MaxLength(100)] string Title,
    [Required, MinLength(1), MaxLength(500)] string Body);

public sealed record ScheduleAnnouncementRequest(
    [Required, MinLength(1), MaxLength(100)] string Title,
    [Required, MinLength(1), MaxLength(500)] string Body,
    [Required] DateTimeOffset SendAt,
    Guid? EventId);

public sealed record ScheduledAnnouncementResponse(
    Guid Id,
    Guid? EventId,
    string Title,
    string Body,
    DateTimeOffset SendAt,
    string Status,
    Guid CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt);

public sealed record NotificationResponse(
    Guid Id,
    Guid UserId,
    string Type,
    string Title,
    string Body,
    IReadOnlyDictionary<string, string> Data,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);

public sealed record NotificationPageResponse(int UnreadCount, IReadOnlyList<NotificationResponse> Items);
