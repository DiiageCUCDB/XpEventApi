using DevFest.Api.Extensions;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[Authorize]
[Route("media")]
public sealed class MediaController(IMediaService media) : BaseController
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
}
