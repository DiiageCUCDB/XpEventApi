using DatabaseExtensions.Api.Contracts;
using DatabaseExtensions.Application.Modules.Notifications;
using DevFest.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatabaseExtensions.Api.Controllers;

[ApiController]
[Authorize]
[Route("notifications")]
public sealed class NotificationsController(
    RegisterDevice registerDevice,
    UnregisterDevice unregisterDevice,
    ListNotifications list,
    MarkNotificationRead markRead,
    MarkAllNotificationsRead markAllRead,
    SendAnnouncement announce) : BaseController
{
    [HttpPost("devices")]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest request,
        CancellationToken ct)
    {
        await registerDevice.ExecuteAsync(new RegisterDeviceCommand(
            User.UserId(), request.Token, request.Platform, User.IsOrganizer()), ct);
        return NoContent();
    }

    [HttpDelete("devices")]
    public async Task<IActionResult> Unregister([FromBody] UnregisterDeviceRequest request,
        CancellationToken ct)
    {
        await unregisterDevice.ExecuteAsync(new UnregisterDeviceCommand(User.UserId(), request.Token), ct);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<NotificationPageResponse>> Inbox([FromQuery] string? unread,
        [FromQuery] int? limit, CancellationToken ct)
    {
        if (unread is not null and not ("true" or "false"))
            return BadRequest(new { error = "invalid", message = "unread must be true or false" });
        if (limit is < 1 or > 100)
            return BadRequest(new { error = "invalid", message = "limit must be between 1 and 100" });

        var page = await list.ExecuteAsync(
            new ListNotificationsQuery(User.UserId(), unread == "true", limit), ct);
        return NotificationPageResponse.From(page);
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        await markAllRead.ExecuteAsync(new MarkAllNotificationsReadCommand(User.UserId()), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        await markRead.ExecuteAsync(new MarkNotificationReadCommand(User.UserId(), id), ct);
        return NoContent();
    }

    [HttpPost("announcements")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Announcement([FromBody] AnnouncementRequest request, CancellationToken ct)
    {
        await announce.ExecuteAsync(new SendAnnouncementCommand(request.Title, request.Body), ct);
        return Accepted(new { queued = true });
    }
}
