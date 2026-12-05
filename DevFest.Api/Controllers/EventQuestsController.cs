using DatabaseExtensions.Api.Contracts;
using DatabaseExtensions.Application.Modules.Quests;
using DatabaseExtensions.Domain.Modules.Quests;
using DevFest.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatabaseExtensions.Api.Controllers;

[ApiController]
[Authorize]
[Route("events/{eventId:guid}")]
public sealed class EventQuestsController(
    CreateQuest createQuest,
    ListEventQuests listQuests,
    ListEventSubmissions listSubmissions) : BaseController
{
    [HttpGet("quests")]
    public async Task<IReadOnlyList<EventQuestResponse>> Quests(Guid eventId,
        CancellationToken ct)
    {
        var quests = await listQuests.ExecuteAsync(new ListEventQuestsQuery(eventId, User.UserId()), ct);
        return quests.Select(EventQuestResponse.From).ToList();
    }

    [HttpPost("quests")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Create(Guid eventId, [FromBody] CreateQuestRequest request, CancellationToken ct)
    {
        var quest = await createQuest.ExecuteAsync(new CreateQuestCommand(
            eventId, request.Title, request.Description, request.XpReward,
            request.Deadline, request.RequiresMedia ?? false), ct);
        return StatusCode(StatusCodes.Status201Created, QuestResponse.From(quest));
    }

    [HttpGet("submissions")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<ActionResult<IReadOnlyList<SubmissionResponse>>> Submissions(Guid eventId,
        [FromQuery] SubmissionStatus? status, [FromQuery] int? limit, CancellationToken ct)
    {
        if (limit is < 1 or > 200)
            return BadRequest(new { error = "invalid", message = "limit must be between 1 and 200" });

        var rows = await listSubmissions.ExecuteAsync(new ListEventSubmissionsQuery(eventId, status, limit), ct);
        return rows.Select(SubmissionResponse.From).ToList();
    }
}
