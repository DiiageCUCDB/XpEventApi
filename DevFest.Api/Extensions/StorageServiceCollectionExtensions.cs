using DevFest.Storage.Client;
using DevFest.Storage.Configuration;
using DevFest.Storage.Interfaces;

namespace DevFest.Api.Extensions;

public static class StorageServiceCollectionExtensions
{
    /// <summary>Registers the S3-compatible file storage and, when enabled, the bucket initializer.</summary>
    public static IServiceCollection AddStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<IFileStorage, S3FileStorage>();
        services.AddHostedService<StorageInitializer>();
        return services;
    }
}
