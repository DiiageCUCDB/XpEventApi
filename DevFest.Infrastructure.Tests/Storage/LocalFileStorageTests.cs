using DevFest.Infrastructure.Security;
using DevFest.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace DevFest.Infrastructure.Tests.Storage;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(Path.GetTempPath(), $"devfest-storage-{Guid.NewGuid():N}");
    private readonly LocalFileStorage _storage;

    public LocalFileStorageTests()
    {
        _storage = new LocalFileStorage(
            Options.Create(new StorageOptions { LocalPath = "uploads" }),
            Options.Create(new JwtOptions { Secret = "test-secret-with-more-than-32-characters" }),
            _rootPath,
            () => new Uri("http://localhost:5073/"));
    }

    [Fact]
    public async Task UploadAndDownloadUseTheLocalDirectory()
    {
        const string key = "uploads/owner/media/image.jpg";
        var contents = new byte[] { 1, 2, 3, 4 };
        var upload = await _storage.CreateUploadUrlAsync(key, "image/jpeg", contents.Length, 60);
        var uploadToken = new Uri(upload.Url).Segments[^1];

        var saved = await _storage.UploadAsync(uploadToken, new MemoryStream(contents), "image/jpeg", contents.Length);

        Assert.True(saved);
        Assert.Equal(contents.Length, (await _storage.HeadAsync(key))?.SizeBytes);

        var downloadUrl = await _storage.CreateDownloadUrlAsync(key, 60);
        var downloadToken = new Uri(downloadUrl).Segments[^1];
        var download = await _storage.OpenDownloadAsync(downloadToken);
        Assert.NotNull(download);
        await using var stream = download.Content;
        using var downloadedContents = new MemoryStream();
        await stream.CopyToAsync(downloadedContents);
        Assert.Equal(contents, downloadedContents.ToArray());
    }

    [Fact]
    public async Task UploadRejectsWrongContentTypeSizeAndTamperedTokens()
    {
        const string key = "uploads/owner/media/image.jpg";
        var upload = await _storage.CreateUploadUrlAsync(key, "image/jpeg", 3, 60);
        var token = new Uri(upload.Url).Segments[^1];

        Assert.False(await _storage.UploadAsync(token, new MemoryStream([1, 2, 3]), "image/png", 3));
        Assert.False(await _storage.UploadAsync(token, new MemoryStream([1, 2, 3, 4]), "image/jpeg", 4));
        Assert.False(await _storage.UploadAsync($"x{token[1..]}", new MemoryStream([1, 2, 3]), "image/jpeg", 3));
        Assert.Null(await _storage.HeadAsync(key));
    }

    [Fact]
    public async Task UploadUrlRejectsUnsafeObjectKeys()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _storage.CreateUploadUrlAsync("uploads/../outside.txt", "text/plain", 1, 60));
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath)) Directory.Delete(_rootPath, recursive: true);
    }
}