using DatabaseExtensions.Api.Contracts;
using DatabaseExtensions.Application.Modules.Media;
using DevFest.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatabaseExtensions.Api.Controllers;

[ApiController]
[Authorize]
[Route("media")]
public sealed class  MediaController(
    RequestUpload requestUpload,
    ConfirmUpload confirmUpload,
    GetDownloadUrl getDownloadUrl) : BaseController
{
    [HttpPost("uploads")]
    public async Task<IActionResult> CreateUpload([FromBody] RequestUploadRequest request,
        CancellationToken ct)
    {
        var result = await requestUpload.ExecuteAsync(new RequestUploadCommand(
            User.UserId(), request.Filename, request.ContentType, request.SizeBytes), ct);
        return StatusCode(StatusCodes.Status201Created, RequestUploadResponse.From(result));
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        await confirmUpload.ExecuteAsync(new ConfirmUploadCommand(id, User.UserId()), ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/download-url")]
    public async Task<DownloadUrlResponse> Download(Guid id, CancellationToken ct)
    {
        var url = await getDownloadUrl.ExecuteAsync(new GetDownloadUrlQuery(
            id, User.UserId(), User.IsOrganizer()), ct);
        return new DownloadUrlResponse(url);
    }
}
