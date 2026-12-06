using DevFest.Storage.Configuration;
using DevFest.Storage.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DevFest.Storage.Client;

/// <summary>Dev convenience: creates the S3 bucket in the background, retrying while the server boots.</summary>
public sealed class StorageInitializer(
    IFileStorage storage,
    IOptions<StorageOptions> options,
    ILogger<StorageInitializer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.AutoCreateBucket) return;

        for (var attempt = 1; attempt <= 10 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await storage.EnsureBucketAsync(stoppingToken);
                logger.LogInformation("S3 bucket {Bucket} is ready", options.Value.Bucket);
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "S3 bucket {Bucket} unavailable (attempt {Attempt}/10)",
                    options.Value.Bucket, attempt);
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }
    }
}
