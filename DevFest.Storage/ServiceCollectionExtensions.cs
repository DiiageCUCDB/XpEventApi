using DevFest.Application.Modules.Media;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DevFest.Storage;

public static class StorageServiceCollectionExtensions
{
    public static IServiceCollection AddStorage(this IServiceCollection services, IConfiguration config,
        string contentRootPath)
    {
        services.Configure<StorageOptions>(config.GetSection(StorageOptions.SectionName));
        services.AddHttpContextAccessor();

        var storageProvider = config.GetValue("Storage:Provider", "Local");
        if (storageProvider.Equals("Local", StringComparison.OrdinalIgnoreCase))
        {
            var signingSecret = config["Jwt:Secret"];
            services.AddSingleton<LocalFileStorage>(sp => new LocalFileStorage(
                sp.GetRequiredService<IOptions<StorageOptions>>(),
                signingSecret ?? string.Empty,
                contentRootPath,
                () =>
                {
                    var request = sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request
                                  ?? throw new InvalidOperationException(
                                      "An active HTTP request is required to create local storage URLs.");
                    return new Uri($"{request.Scheme}://{request.Host}{request.PathBase}/", UriKind.Absolute);
                }));
            services.AddSingleton<IFileStorage>(sp => sp.GetRequiredService<LocalFileStorage>());
        }
        else if (storageProvider.Equals("S3", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<S3FileStorage>();
            services.AddSingleton<IFileStorage>(sp => sp.GetRequiredService<S3FileStorage>());
            services.AddHostedService<StorageInitializer>();
        }
        else
        {
            throw new InvalidOperationException("Storage:Provider must be either 'Local' or 'S3'.");
        }

        return services;
    }
}