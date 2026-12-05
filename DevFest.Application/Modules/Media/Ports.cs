using DatabaseExtensions.Domain.Modules.Media;

namespace DatabaseExtensions.Application.Modules.Media;

public sealed record SignedUpload(string Url, string Method, Dictionary<string, string> Headers, DateTimeOffset ExpiresAt);

public sealed record StoredObject(long SizeBytes);

public interface IFileStorage
{
    Task<SignedUpload> CreateUploadUrlAsync(string key, string contentType, long sizeBytes, int ttlSeconds,
        CancellationToken ct = default);
    Task<StoredObject?> HeadAsync(string key, CancellationToken ct = default);
    Task<string> CreateDownloadUrlAsync(string key, int ttlSeconds, CancellationToken ct = default);
}

public interface IMediaRepository
{
    Task<MediaFile?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<MediaFile>> FindManyByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task SaveAsync(MediaFile file, CancellationToken ct = default);
}

public sealed record MediaConfig(int UploadUrlTtlSeconds, int DownloadUrlTtlSeconds);
