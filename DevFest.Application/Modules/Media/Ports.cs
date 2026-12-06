using DevFest.Domain.Modules.Media;

namespace DevFest.Application.Modules.Media;

public sealed record SignedUpload(string Url, string Method, Dictionary<string, string> Headers, DateTimeOffset ExpiresAt);

public sealed record StoredObject(long SizeBytes);

public interface IFileStorage
{
    Task<SignedUpload> CreateUploadUrlAsync(string key, string contentType, long sizeBytes, int ttlSeconds,
        CancellationToken ct = default);
    Task<StoredObject?> HeadAsync(string key, CancellationToken ct = default);
    Task<string> CreateDownloadUrlAsync(string key, int ttlSeconds, CancellationToken ct = default);
}

public sealed record LocalDownload(Stream Content, string FileName);

public interface ILocalFileTransfer
{
    Task<bool> UploadAsync(string token, Stream content, string? contentType, long? contentLength,
        CancellationToken ct = default);
    Task<LocalDownload?> OpenDownloadAsync(string token, CancellationToken ct = default);
}

public interface IMediaRepository
{
    Task<MediaFile?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<MediaFile>> FindManyByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task SaveAsync(MediaFile file, CancellationToken ct = default);
}

public sealed record MediaConfig(int UploadUrlTtlSeconds, int DownloadUrlTtlSeconds);
