using DevFest.Storage.Client;
using DevFest.Storage.Configuration;
using DevFest.Storage.Interfaces;
using Microsoft.Extensions.Options;

namespace DevFest.Api.Extensions;

public static class StorageServiceCollectionExtensions
{
    /// <summary>Registers local-disk (default) or S3-compatible storage depending on <c>Storage:Provider</c>.</summary>
    public static IServiceCollection AddStorage(this IServiceCollection services, IConfiguration configuration,
        string contentRootPath)
    {
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddHttpContextAccessor();

        var provider = configuration.GetValue("Storage:Provider", "Local")!;
        if (provider.Equals("Local", StringComparison.OrdinalIgnoreCase))
        {
            var signingSecret = configuration["Jwt:Secret"] ?? string.Empty;
            services.AddSingleton(sp => new LocalFileStorage(
                sp.GetRequiredService<IOptions<StorageOptions>>(),
                signingSecret,
                contentRootPath,
                () =>
                {
                    var request = sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request
                                  ?? throw new InvalidOperationException(
                                      "An active HTTP request is required to create local storage URLs.");
                    return new Uri($"{request.Scheme}://{request.Host}{request.PathBase}/", UriKind.Absolute);
                }));
            services.AddSingleton<IFileStorage>(sp => sp.GetRequiredService<LocalFileStorage>());
            services.AddSingleton<ILocalFileTransfer>(sp => sp.GetRequiredService<LocalFileStorage>());
        }
        else if (provider.Equals("S3", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IFileStorage, S3FileStorage>();
            services.AddHostedService<StorageInitializer>();
        }
        else
        {
            throw new InvalidOperationException("Storage:Provider must be either 'Local' or 'S3'.");
        }

        return services;
    }
}
