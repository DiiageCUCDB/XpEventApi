namespace DevFest.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string Provider { get; set; } = "Local";
    public string LocalPath { get; set; } = "uploads";
    public string PublicBaseUrl { get; set; } = "";
    public string ServiceUrl { get; set; } = "http://localhost:8333";
    public string AccessKey { get; set; } = "devfest";
    public string SecretKey { get; set; } = "devfest-secret";
    public string Bucket { get; set; } = "devfest-media";
    public string Region { get; set; } = "us-east-1";
    public bool ForcePathStyle { get; set; } = true;
    public int UploadUrlTtlSeconds { get; set; } = 600;
    public int DownloadUrlTtlSeconds { get; set; } = 600;
    public bool AutoCreateBucket { get; set; }
}
