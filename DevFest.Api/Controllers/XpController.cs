using DevFest.Api.Extensions;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[Authorize]
[Route("events/{eventId:guid}/xp")]
public sealed class XpController(IXpService xp) : BaseController
{
    [HttpGet("me")]
    public Task<XpProgressResponse> Me(Guid eventId, CancellationToken ct) =>
        xp.GetProgressAsync(eventId, User.UserId(), ct);

    [HttpGet("leaderboard")]
    public async Task<ActionResult<IReadOnlyList<LeaderboardEntryResponse>>> Leaderboard(Guid eventId,
        [FromQuery] int? limit, CancellationToken ct)
    {
        if (limit is < 1 or > 100)
            return BadRequest(new { error = "invalid", message = "limit must be between 1 and 100" });

        return Ok(await xp.GetLeaderboardAsync(eventId, limit, ct));
    }

    [HttpPost("awards")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Award(Guid eventId, [FromBody] AwardXpRequest request, CancellationToken ct)
    {
        var result = await xp.AwardAsync(eventId, request.UserId, request.Amount, request.Reason,
            XpSourceType.MANUAL, Guid.NewGuid(), User.UserId(), ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
