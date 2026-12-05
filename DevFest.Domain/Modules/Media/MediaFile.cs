using DatabaseExtensions.Domain.Common;

namespace DatabaseExtensions.Domain.Modules.Media;

public enum MediaKind
{
    VIDEO,
    IMAGE,
    DOCUMENT,
}

public enum MediaStatus
{
    PENDING,
    READY,
}

public sealed class MediaNotFoundError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Media {id} not found");

public sealed class UnsupportedMediaTypeError(string type)
    : DomainError(DomainErrorKind.Invalid, $"File type {type} is not allowed");

public sealed class FileTooLargeError(long maxMb)
    : DomainError(DomainErrorKind.Invalid, $"File exceeds the {maxMb} MB limit for this type");

public sealed class UploadNotFoundError()
    : DomainError(DomainErrorKind.Invalid, "The file was not uploaded yet");

public sealed class UploadMismatchError()
    : DomainError(DomainErrorKind.Invalid, "Uploaded file size does not match what was declared");

public sealed class MediaNotReadyError()
    : DomainError(DomainErrorKind.Conflict, "Upload not confirmed yet");

public sealed class MediaForbiddenError()
    : DomainError(DomainErrorKind.Forbidden, "You cannot access this file");

public sealed class MediaFile
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string ObjectKey { get; private set; } = null!;
    public string OriginalName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public MediaKind Kind { get; private set; }
    public long SizeBytes { get; private set; }
    public MediaStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }

    private MediaFile() { }

    public static MediaFile Reconstitute(Guid id, Guid ownerId, string objectKey, string originalName,
        string contentType, MediaKind kind, long sizeBytes, MediaStatus status,
        DateTimeOffset createdAt, DateTimeOffset? confirmedAt) =>
        new()
        {
            Id = id,
            OwnerId = ownerId,
            ObjectKey = objectKey,
            OriginalName = originalName,
            ContentType = contentType,
            Kind = kind,
            SizeBytes = sizeBytes,
            Status = status,
            CreatedAt = createdAt,
            ConfirmedAt = confirmedAt,
        };

    public static MediaFile Request(Guid id, Guid ownerId, string originalName, string contentType,
        MediaKind kind, long sizeBytes, DateTimeOffset now)
    {
        var safeName = SafeName(originalName);
        return new MediaFile
        {
            Id = id,
            OwnerId = ownerId,
            ObjectKey = $"uploads/{ownerId}/{id}/{safeName}",
            OriginalName = originalName,
            ContentType = contentType,
            Kind = kind,
            SizeBytes = sizeBytes,
            Status = MediaStatus.PENDING,
            CreatedAt = now,
        };
    }

    public void MarkReady(DateTimeOffset now)
    {
        if (Status == MediaStatus.READY) return;
        Status = MediaStatus.READY;
        ConfirmedAt = now;
    }

    public bool CanBeReadBy(Guid userId, bool isOrganizer) => isOrganizer || userId == OwnerId;

    private static string SafeName(string name)
    {
        var chars = name.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-' ? c : '_').ToArray();
        var safe = new string(chars);
        return safe.Length <= 100 ? safe : safe[^100..];
    }
}

public static class MediaPolicy
{
    private const long Mb = 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, (MediaKind Kind, long MaxBytes)> Rules =
        new Dictionary<string, (MediaKind, long)>
        {
            ["video/mp4"] = (MediaKind.VIDEO, 500 * Mb),
            ["video/quicktime"] = (MediaKind.VIDEO, 500 * Mb),
            ["image/jpeg"] = (MediaKind.IMAGE, 20 * Mb),
            ["image/png"] = (MediaKind.IMAGE, 20 * Mb),
            ["application/pdf"] = (MediaKind.DOCUMENT, 20 * Mb),
        };

    public static MediaKind Check(string contentType, long sizeBytes)
    {
        if (!Rules.TryGetValue(contentType, out var rule)) throw new UnsupportedMediaTypeError(contentType);
        if (sizeBytes <= 0 || sizeBytes > rule.MaxBytes) throw new FileTooLargeError(rule.MaxBytes / Mb);
        return rule.Kind;
    }
}
