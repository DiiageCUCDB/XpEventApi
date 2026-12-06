using DevFest.Storage.Models;

namespace DevFest.Storage.Interfaces;

public interface IFileStorage
{
    Task<SignedUpload> CreateUploadUrlAsync(string key, string contentType, long sizeBytes, int ttlSeconds,
        CancellationToken ct = default);
    Task<StoredObject?> HeadAsync(string key, CancellationToken ct = default);
    Task<string> CreateDownloadUrlAsync(string key, int ttlSeconds, CancellationToken ct = default);
    Task EnsureBucketAsync(CancellationToken ct = default);
}
