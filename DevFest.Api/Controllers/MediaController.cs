using DevFest.Api.Extensions;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using DevFest.Storage.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[Authorize]
[Route("media")]
public sealed class MediaController(IMediaService media, IServiceProvider services) : BaseController
{
    [HttpPost("uploads")]
    public async Task<IActionResult> CreateUpload([FromBody] RequestUploadRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await media.RequestUploadAsync(User.UserId(), request, ct));

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        await media.ConfirmUploadAsync(id, User.UserId(), ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/download-url")]
    public Task<DownloadUrlResponse> Download(Guid id, CancellationToken ct) =>
        media.GetDownloadUrlAsync(id, User.UserId(), User.IsOrganizer(), ct);

    /// <summary>Token-signed upload target used by the Local storage provider (the token is the authorization).</summary>
    [AllowAnonymous]
    [HttpPut("local-uploads/{token}")]
    [RequestSizeLimit(524_288_000)]
    public async Task<IActionResult> UploadLocal(string token, CancellationToken ct)
    {
        var local = services.GetService<ILocalFileTransfer>();
        if (local is null) return NotFound();

        var uploaded = await local.UploadAsync(token, Request.Body, Request.ContentType, Request.ContentLength, ct);
        return uploaded ? NoContent() : NotFound();
    }

    /// <summary>Token-signed download used by the Local storage provider.</summary>
    [AllowAnonymous]
    [HttpGet("local-downloads/{token}")]
    public async Task<IActionResult> DownloadLocal(string token, CancellationToken ct)
    {
        var local = services.GetService<ILocalFileTransfer>();
        if (local is null) return NotFound();

        var download = await local.OpenDownloadAsync(token, ct);
        if (download is null) return NotFound();
        return File(download.Content, "application/octet-stream", download.FileName);
    }
}
