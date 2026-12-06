using DevFest.Application.Common;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using DevFest.Domain.Exceptions;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using DevFest.Storage.Configuration;
using DevFest.Storage.Interfaces;
using Microsoft.Extensions.Options;

namespace DevFest.Application.Services;

public sealed class MediaService(
    IMediaRepository files,
    IFileStorage storage,
    IOptions<StorageOptions> options,
    TimeProvider clock) : IMediaService
{
    public async Task<RequestUploadResponse> RequestUploadAsync(Guid ownerId, RequestUploadRequest request,
        CancellationToken ct = default)
    {
        var kind = MediaPolicy.Check(request.ContentType, request.SizeBytes);
        var id = Guid.NewGuid();
        var media = new MediaFile
        {
            Id = id,
            OwnerId = ownerId,
            ObjectKey = $"uploads/{ownerId}/{id}/{MediaPolicy.SafeName(request.Filename)}",
            OriginalName = request.Filename,
            ContentType = request.ContentType,
            Kind = kind,
            SizeBytes = request.SizeBytes,
            Status = MediaStatus.PENDING,
            CreatedAt = clock.GetUtcNow(),
        };

        var upload = await storage.CreateUploadUrlAsync(media.ObjectKey, media.ContentType, media.SizeBytes,
            options.Value.UploadUrlTtlSeconds, ct);

        await files.SaveAsync(media, ct);
        return new RequestUploadResponse(media.Id,
            new UploadTicketResponse(upload.Url, upload.Method, upload.Headers, upload.ExpiresAt));
    }

    public async Task ConfirmUploadAsync(Guid mediaId, Guid ownerId, CancellationToken ct = default)
    {
        var media = await files.FindByIdAsync(mediaId, ct) ?? throw new MediaNotFoundError(mediaId);
        if (media.OwnerId != ownerId) throw new MediaForbiddenError();

        var stored = await storage.HeadAsync(media.ObjectKey, ct);
        if (stored is null) throw new UploadNotFoundError();
        if (stored.SizeBytes != media.SizeBytes) throw new UploadMismatchError();

        if (media.Status == MediaStatus.READY) return;
        media.Status = MediaStatus.READY;
        media.ConfirmedAt = clock.GetUtcNow();
        await files.SaveAsync(media, ct);
    }

    public async Task<DownloadUrlResponse> GetDownloadUrlAsync(Guid mediaId, Guid userId, bool isOrganizer,
        CancellationToken ct = default)
    {
        var media = await files.FindByIdAsync(mediaId, ct) ?? throw new MediaNotFoundError(mediaId);
        if (media.Status != MediaStatus.READY) throw new MediaNotReadyError();
        if (!isOrganizer && media.OwnerId != userId) throw new MediaForbiddenError();

        var url = await storage.CreateDownloadUrlAsync(media.ObjectKey, options.Value.DownloadUrlTtlSeconds, ct);
        return new DownloadUrlResponse(url);
    }
}
