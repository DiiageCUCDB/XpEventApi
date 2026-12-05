using DatabaseExtensions.Api.Contracts;
using DatabaseExtensions.Application.Modules.Xp;
using DatabaseExtensions.Domain.Modules.Xp;
using DevFest.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatabaseExtensions.Api.Controllers;

[ApiController]
[Authorize]
[Route("events/{eventId:guid}/xp")]
public sealed class XpController(
    AwardXp awardXp,
    GetXpProgress getProgress,
    GetLeaderboard getLeaderboard) : BaseController
{
    [HttpGet("me")]
    public async Task<XpProgressResponse> Me(Guid eventId, CancellationToken ct)
    {
        var progress = await getProgress.ExecuteAsync(new GetXpProgressQuery(eventId, User.UserId()), ct);
        return XpProgressResponse.From(progress);
    }

    [HttpGet("leaderboard")]
    public async Task<ActionResult<IReadOnlyList<LeaderboardEntryResponse>>> Leaderboard(Guid eventId,
        [FromQuery] int? limit, CancellationToken ct)
    {
        if (limit is < 1 or > 100)
            return BadRequest(new { error = "invalid", message = "limit must be between 1 and 100" });

        var rows = await getLeaderboard.ExecuteAsync(new GetLeaderboardQuery(eventId, limit), ct);
        return rows.Select(LeaderboardEntryResponse.From).ToList();
    }

    [HttpPost("awards")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Award(Guid eventId, [FromBody] AwardXpRequest request,
        CancellationToken ct)
    {
        var result = await awardXp.ExecuteAsync(new AwardXpCommand(
            eventId, request.UserId, request.Amount, request.Reason,
            XpSourceType.MANUAL, Guid.NewGuid(), User.UserId()), ct);
        return StatusCode(StatusCodes.Status201Created, new AwardXpResponse(result.Awarded, result.Total));
    }
}
