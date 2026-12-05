using DatabaseExtensions.Domain.Modules.Media;

namespace DatabaseExtensions.Application.Modules.Media;

public sealed record RequestUploadCommand(Guid OwnerId, string OriginalName, string ContentType, long SizeBytes,
    DateTimeOffset? Now = null);

public sealed record RequestUploadResult(Guid MediaId, SignedUpload Upload);

public sealed class RequestUpload(
    IMediaRepository files,
    IFileStorage storage,
    MediaConfig config,
    TimeProvider clock)
{
    public async Task<RequestUploadResult> ExecuteAsync(RequestUploadCommand input, CancellationToken ct = default)
    {
        var kind = MediaPolicy.Check(input.ContentType, input.SizeBytes);
        var media = MediaFile.Request(Guid.NewGuid(), input.OwnerId, input.OriginalName, input.ContentType,
            kind, input.SizeBytes, input.Now ?? clock.GetUtcNow());

        var upload = await storage.CreateUploadUrlAsync(media.ObjectKey, media.ContentType, media.SizeBytes,
            config.UploadUrlTtlSeconds, ct);

        await files.SaveAsync(media, ct);
        return new RequestUploadResult(media.Id, upload);
    }
}

public sealed record ConfirmUploadCommand(Guid MediaId, Guid OwnerId);

public sealed class ConfirmUpload(IMediaRepository files, IFileStorage storage)
{
    public async Task<MediaFile> ExecuteAsync(ConfirmUploadCommand input, CancellationToken ct = default)
    {
        var media = await files.FindByIdAsync(input.MediaId, ct) ?? throw new MediaNotFoundError(input.MediaId);
        if (media.OwnerId != input.OwnerId) throw new MediaForbiddenError();

        var stored = await storage.HeadAsync(media.ObjectKey, ct);
        if (stored is null) throw new UploadNotFoundError();
        if (stored.SizeBytes != media.SizeBytes) throw new UploadMismatchError();

        media.MarkReady(DateTimeOffset.UtcNow);
        await files.SaveAsync(media, ct);
        return media;
    }
}

public sealed record GetDownloadUrlQuery(Guid MediaId, Guid? UserId, bool IsOrganizer);

public sealed class GetDownloadUrl(IMediaRepository files, IFileStorage storage, MediaConfig config)
{
    public async Task<string> ExecuteAsync(GetDownloadUrlQuery input, CancellationToken ct = default)
    {
        var media = await files.FindByIdAsync(input.MediaId, ct) ?? throw new MediaNotFoundError(input.MediaId);
        if (media.Status != MediaStatus.READY) throw new MediaNotReadyError();
        if (input.UserId is null || !media.CanBeReadBy(input.UserId.Value, input.IsOrganizer))
            throw new MediaForbiddenError();

        return await storage.CreateDownloadUrlAsync(media.ObjectKey, config.DownloadUrlTtlSeconds, ct);
    }
}

public sealed class VerifyOwnedMedia(IMediaRepository files)
{
    public async Task<IReadOnlyList<Guid>> ExecuteAsync(Guid ownerId, IReadOnlyCollection<Guid> mediaIds,
        CancellationToken ct = default)
    {
        var found = (await files.FindManyByIdsAsync(mediaIds, ct)).ToDictionary(m => m.Id);
        return mediaIds.Where(id =>
            !found.TryGetValue(id, out var media) || media.OwnerId != ownerId || media.Status != MediaStatus.READY).ToList();
    }
}
