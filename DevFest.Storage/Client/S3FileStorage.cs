using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using DevFest.Storage.Configuration;
using DevFest.Storage.Interfaces;
using DevFest.Storage.Models;
using Microsoft.Extensions.Options;

namespace DevFest.Storage.Client;

/// <summary>S3-compatible storage (SeaweedFS / MinIO / AWS): presigned PUT + GET, HEAD for confirmation.</summary>
public sealed class S3FileStorage : IFileStorage, IDisposable
{
    private readonly StorageOptions _options;
    private readonly AmazonS3Client _client;

    public S3FileStorage(IOptions<StorageOptions> options)
    {
        _options = options.Value;
        _client = new AmazonS3Client(
            new BasicAWSCredentials(_options.AccessKey, _options.SecretKey),
            new AmazonS3Config
            {
                ServiceURL = _options.ServiceUrl,
                ForcePathStyle = _options.ForcePathStyle,
                AuthenticationRegion = _options.Region,
            });
    }

    private Protocol UrlProtocol =>
        _options.ServiceUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? Protocol.HTTP : Protocol.HTTPS;

    public Task<SignedUpload> CreateUploadUrlAsync(string key, string contentType, long sizeBytes, int ttlSeconds,
        CancellationToken ct = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _options.Bucket,
            Key = key,
            Verb = HttpVerb.PUT,
            Protocol = UrlProtocol,
            ContentType = contentType,
            Expires = DateTime.UtcNow.AddSeconds(ttlSeconds),
        };

        var url = _client.GetPreSignedURL(request);
        return Task.FromResult(new SignedUpload(url, "PUT",
            new Dictionary<string, string> { ["Content-Type"] = contentType },
            DateTimeOffset.UtcNow.AddSeconds(ttlSeconds)));
    }

    public async Task EnsureBucketAsync(CancellationToken ct = default)
    {
        try
        {
            await _client.PutBucketAsync(new PutBucketRequest { BucketName = _options.Bucket }, ct);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode is System.Net.HttpStatusCode.Conflict
                                           or System.Net.HttpStatusCode.OK
                                           || ex.ErrorCode is "BucketAlreadyOwnedByYou" or "BucketAlreadyExists")
        {
        }
    }

    public async Task<StoredObject?> HeadAsync(string key, CancellationToken ct = default)
    {
        try
        {
            var meta = await _client.GetObjectMetadataAsync(_options.Bucket, key, ct);
            return new StoredObject(meta.ContentLength);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task<string> CreateDownloadUrlAsync(string key, int ttlSeconds, CancellationToken ct = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _options.Bucket,
            Key = key,
            Verb = HttpVerb.GET,
            Protocol = UrlProtocol,
            Expires = DateTime.UtcNow.AddSeconds(ttlSeconds),
        };

        return Task.FromResult(_client.GetPreSignedURL(request));
    }

    public void Dispose() => _client.Dispose();
}
