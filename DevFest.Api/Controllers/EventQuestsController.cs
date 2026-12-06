using DevFest.Api.Extensions;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[Authorize]
[Route("events/{eventId:guid}")]
public sealed class EventQuestsController(IQuestService quests) : BaseController
{
    [HttpGet("quests")]
    public Task<IReadOnlyList<EventQuestResponse>> Quests(Guid eventId, CancellationToken ct) =>
        quests.ListForEventAsync(eventId, User.UserId(), ct);

    [HttpPost("quests")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Create(Guid eventId, [FromBody] CreateQuestRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await quests.CreateAsync(eventId, request, ct));

    [HttpGet("submissions")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<ActionResult<IReadOnlyList<SubmissionResponse>>> Submissions(Guid eventId,
        [FromQuery] SubmissionStatus? status, [FromQuery] int? limit, CancellationToken ct)
    {
        if (limit is < 1 or > 200)
            return BadRequest(new { error = "invalid", message = "limit must be between 1 and 200" });

        return Ok(await quests.ListSubmissionsAsync(eventId, status, limit, ct));
    }
}
