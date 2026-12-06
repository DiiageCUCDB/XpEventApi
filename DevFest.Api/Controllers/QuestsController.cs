using DevFest.Api.Extensions;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[Authorize]
[Route("quests")]
public sealed class QuestsController(IQuestService quests) : BaseController
{
    [HttpPost("{questId:guid}/submissions")]
    public async Task<IActionResult> Submit(Guid questId, [FromBody] SubmitDeliverableRequest request,
        CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await quests.SubmitAsync(User.UserId(), questId, request, ct));

    [HttpPatch("submissions/{id:guid}/review")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Review(Guid id, [FromBody] ReviewSubmissionRequest request, CancellationToken ct)
    {
        await quests.ReviewAsync(id, User.UserId(), request, ct);
        return NoContent();
    }
}
