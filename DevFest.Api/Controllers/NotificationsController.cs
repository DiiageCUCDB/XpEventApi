using DevFest.Api.Extensions;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[Authorize]
[Route("notifications")]
public sealed class NotificationsController(INotificationService notifications) : BaseController
{
    [HttpPost("devices")]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest request, CancellationToken ct)
    {
        await notifications.RegisterDeviceAsync(User.UserId(), request, User.IsOrganizer(), ct);
        return NoContent();
    }

    [HttpDelete("devices")]
    public async Task<IActionResult> Unregister([FromBody] UnregisterDeviceRequest request, CancellationToken ct)
    {
        await notifications.UnregisterDeviceAsync(User.UserId(), request, ct);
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

        return Ok(await notifications.ListAsync(User.UserId(), unread == "true", limit, ct));
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(User.UserId(), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        await notifications.MarkReadAsync(User.UserId(), id, ct);
        return NoContent();
    }

    [HttpPost("announcements")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Announcement([FromBody] AnnouncementRequest request, CancellationToken ct)
    {
        await notifications.SendAnnouncementAsync(request.Title, request.Body, ct: ct);
        return Accepted(new { queued = true });
    }

    [HttpPost("announcements/scheduled")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Schedule([FromBody] ScheduleAnnouncementRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created,
            await notifications.ScheduleAnnouncementAsync(User.UserId(), request, ct));

    [HttpGet("announcements/scheduled")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<ActionResult<IReadOnlyList<ScheduledAnnouncementResponse>>> Scheduled(
        [FromQuery] Guid? eventId, [FromQuery] int? limit, CancellationToken ct)
    {
        if (limit is < 1 or > 100)
            return BadRequest(new { error = "invalid", message = "limit must be between 1 and 100" });

        return Ok(await notifications.ListScheduledAsync(eventId, limit, ct));
    }

    [HttpDelete("announcements/scheduled/{id:guid}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> CancelScheduled(Guid id, CancellationToken ct)
    {
        await notifications.CancelScheduledAsync(id, ct);
        return NoContent();
    }
}
