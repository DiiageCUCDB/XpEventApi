using DatabaseExtensions.Api.Contracts;
using DatabaseExtensions.Application.Modules.Quests;
using DevFest.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatabaseExtensions.Api.Controllers;

[ApiController]
[Authorize]
[Route("quests")]
public sealed class QuestsController(SubmitDeliverable submitDeliverable, ReviewSubmission reviewSubmission)
    : BaseController
{
    [HttpPost("{questId:guid}/submissions")]
    public async Task<IActionResult> Submit(Guid questId, [FromBody] SubmitDeliverableRequest request,
        CancellationToken ct)
    {
        var submissionId = await submitDeliverable.ExecuteAsync(new SubmitDeliverableCommand(
            User.UserId(), questId, request.MediaIds, request.Comment), ct);
        return StatusCode(StatusCodes.Status201Created, new SubmitDeliverableResponse(submissionId));
    }

    [HttpPatch("submissions/{id:guid}/review")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Review(Guid id, [FromBody] ReviewSubmissionRequest request,
        CancellationToken ct)
    {
        await reviewSubmission.ExecuteAsync(new ReviewSubmissionCommand(
            id, User.UserId(), request.Approved, request.Reason), ct);
        return NoContent();
    }
}
