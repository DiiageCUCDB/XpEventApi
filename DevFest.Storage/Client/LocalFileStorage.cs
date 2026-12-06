using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DevFest.Storage.Configuration;
using DevFest.Storage.Interfaces;
using DevFest.Storage.Models;
using Microsoft.Extensions.Options;

namespace DevFest.Storage.Client;

public sealed class LocalFileStorage : IFileStorage, ILocalFileTransfer
{
    private readonly StorageOptions _options;
    private readonly string _rootPath;
    private readonly byte[] _signingKey;
    private readonly Func<Uri> _getApiBaseUri;

    public LocalFileStorage(IOptions<StorageOptions> options, string signingSecret,
        string contentRootPath, Func<Uri> getApiBaseUri)
    {
        _options = options.Value;
        if (string.IsNullOrWhiteSpace(_options.LocalPath))
            throw new InvalidOperationException("Storage:LocalPath must be set when using local storage.");

        _rootPath = Path.GetFullPath(Path.IsPathRooted(_options.LocalPath)
            ? _options.LocalPath
            : Path.Combine(contentRootPath, _options.LocalPath));
        if (string.IsNullOrWhiteSpace(signingSecret))
            throw new InvalidOperationException("Jwt:Secret must be set when using local storage.");

        _signingKey = SHA256.HashData(Encoding.UTF8.GetBytes(signingSecret));
        _getApiBaseUri = getApiBaseUri;
        Directory.CreateDirectory(_rootPath);
    }

    public Task<SignedUpload> CreateUploadUrlAsync(string key, string contentType, long sizeBytes, int ttlSeconds,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!IsSafeKey(key)) throw new ArgumentException("Invalid object key.", nameof(key));

        var expiresAt = DateTimeOffset.UtcNow.AddSeconds(ttlSeconds);
        var token = CreateToken(new LocalTransferToken("upload", key, contentType, sizeBytes,
            expiresAt.ToUnixTimeSeconds()));
        var url = BuildUrl($"media/local-uploads/{token}");
        return Task.FromResult(new SignedUpload(url, "PUT",
            new Dictionary<string, string> { ["Content-Type"] = contentType }, expiresAt));
    }

    public Task<StoredObject?> HeadAsync(string key, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var path = GetFilePath(key);
        var file = new FileInfo(path);
        return Task.FromResult(file.Exists ? new StoredObject(file.Length) : null);
    }

    public Task EnsureBucketAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task<string> CreateDownloadUrlAsync(string key, int ttlSeconds, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!IsSafeKey(key)) throw new ArgumentException("Invalid object key.", nameof(key));

        var expiresAt = DateTimeOffset.UtcNow.AddSeconds(ttlSeconds);
        var token = CreateToken(new LocalTransferToken("download", key, null, 0, expiresAt.ToUnixTimeSeconds()));
        return Task.FromResult(BuildUrl($"media/local-downloads/{token}"));
    }

    public async Task<bool> UploadAsync(string token, Stream content, string? contentType, long? contentLength,
        CancellationToken ct = default)
    {
        var grant = ValidateToken(token, "upload");
        if (grant is null || !string.Equals(grant.ContentType, contentType, StringComparison.OrdinalIgnoreCase)
            || contentLength is not null && contentLength != grant.SizeBytes)
            return false;

        var path = GetFilePath(grant.Key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.upload";
        try
        {
            await using (var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write,
                             FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                var buffer = new byte[81920];
                long totalBytes = 0;
                while (true)
                {
                    var read = await content.ReadAsync(buffer, ct);
                    if (read == 0) break;
                    totalBytes += read;
                    if (totalBytes > grant.SizeBytes) return false;
                    await output.WriteAsync(buffer.AsMemory(0, read), ct);
                }

                if (totalBytes != grant.SizeBytes) return false;
            }

            try
            {
                File.Move(temporaryPath, path);
                return true;
            }
            catch (IOException) when (File.Exists(path))
            {
                return false;
            }
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    public Task<LocalDownload?> OpenDownloadAsync(string token, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var grant = ValidateToken(token, "download");
        if (grant is null) return Task.FromResult<LocalDownload?>(null);

        var path = GetFilePath(grant.Key);
        if (!File.Exists(path)) return Task.FromResult<LocalDownload?>(null);

        Stream content = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult<LocalDownload?>(new LocalDownload(content, Path.GetFileName(path)));
    }

    private string BuildUrl(string path)
    {
        var baseUri = string.IsNullOrWhiteSpace(_options.PublicBaseUrl)
            ? _getApiBaseUri()
            : new Uri(_options.PublicBaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
        return new Uri(baseUri, path).AbsoluteUri;
    }

    private string CreateToken(LocalTransferToken transfer)
    {
        var payload = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(transfer));
        var signature = HMACSHA256.HashData(_signingKey, Encoding.UTF8.GetBytes(payload));
        return $"{payload}.{Base64UrlEncode(signature)}";
    }

    private LocalTransferToken? ValidateToken(string token, string purpose)
    {
        var separator = token.IndexOf('.');
        if (separator <= 0 || separator == token.Length - 1) return null;

        var payload = token[..separator];
        byte[] suppliedSignature;
        byte[] payloadBytes;
        try
        {
            suppliedSignature = Base64UrlDecode(token[(separator + 1)..]);
            payloadBytes = Base64UrlDecode(payload);
        }
        catch (FormatException)
        {
            return null;
        }

        var expectedSignature = HMACSHA256.HashData(_signingKey, Encoding.UTF8.GetBytes(payload));
        if (!CryptographicOperations.FixedTimeEquals(suppliedSignature, expectedSignature)) return null;

        LocalTransferToken? grant;
        try
        {
            grant = JsonSerializer.Deserialize<LocalTransferToken>(payloadBytes);
        }
        catch (JsonException)
        {
            return null;
        }

        return grant is not null
               && grant.Purpose == purpose
               && grant.ExpiresAt >= DateTimeOffset.UtcNow.ToUnixTimeSeconds()
               && IsSafeKey(grant.Key)
            ? grant
            : null;
    }

    private string GetFilePath(string key)
    {
        if (!IsSafeKey(key)) throw new ArgumentException("Invalid object key.", nameof(key));

        var path = Path.GetFullPath(Path.Combine(_rootPath, key.Replace('/', Path.DirectorySeparatorChar)));
        var rootPrefix = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;
        if (!path.StartsWith(rootPrefix, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new ArgumentException("Invalid object key.", nameof(key));
        return path;
    }

    private static bool IsSafeKey(string key) =>
        !string.IsNullOrWhiteSpace(key)
        && key.Split('/').All(segment => segment.Length > 0 && segment is not "." and not ".."
            && segment.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-'));

    private static string Base64UrlEncode(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        base64 += new string('=', (4 - base64.Length % 4) % 4);
        return Convert.FromBase64String(base64);
    }

    private sealed record LocalTransferToken(string Purpose, string Key, string? ContentType, long SizeBytes,
        long ExpiresAt);
}
