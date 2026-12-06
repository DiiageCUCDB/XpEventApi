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

public interface ILocalFileTransfer
{
    Task<bool> UploadAsync(string token, Stream content, string? contentType, long? contentLength,
        CancellationToken ct = default);
    Task<LocalDownload?> OpenDownloadAsync(string token, CancellationToken ct = default);
}
