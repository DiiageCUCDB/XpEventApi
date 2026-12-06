using DevFest.Api.Extensions;
using DevFest.Api.Contracts;
using DevFest.Application.Modules.Media;
using DevFest.Api.Controllers;
using DevFest.Infrastructure.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[ApiController]
[Authorize]
[Route("media")]
public sealed class  MediaController(
    RequestUpload requestUpload,
    ConfirmUpload confirmUpload,
    GetDownloadUrl getDownloadUrl,
    IFileStorage storage) : BaseController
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

    [AllowAnonymous]
    [HttpPut("local-uploads/{token}")]
    [RequestSizeLimit(524_288_000)]
    public async Task<IActionResult> UploadLocal(string token, CancellationToken ct)
    {
        if (storage is not LocalFileStorage localStorage) return NotFound();

        var uploaded = await localStorage.UploadAsync(token, Request.Body, Request.ContentType,
            Request.ContentLength, ct);
        return uploaded ? NoContent() : NotFound();
    }

    [AllowAnonymous]
    [HttpGet("local-downloads/{token}")]
    public async Task<IActionResult> DownloadLocal(string token, CancellationToken ct)
    {
        if (storage is not LocalFileStorage localStorage) return NotFound();

        var download = await localStorage.OpenDownloadAsync(token, ct);
        if (download is null) return NotFound();
        return File(download.Content, "application/octet-stream", download.FileName);
    }
}
