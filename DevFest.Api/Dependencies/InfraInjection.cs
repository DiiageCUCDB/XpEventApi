using DevFest.Application.Common;
using DevFest.Application.Modules.Events;
using DevFest.Application.Modules.Identity;
using DevFest.Application.Modules.Media;
using DevFest.Application.Modules.Notifications;
using DevFest.Application.Modules.Quests;
using DevFest.Application.Modules.Xp;
using DevFest.Infrastructure.Messaging;
using DevFest.Infrastructure.Modules.Events;
using DevFest.Infrastructure.Modules.Identity;
using DevFest.Infrastructure.Modules.Media;
using DevFest.Infrastructure.Modules.Notifications;
using DevFest.Infrastructure.Modules.Quests;
using DevFest.Infrastructure.Modules.Xp;
using DevFest.Infrastructure.Security;
using DevFest.Infrastructure.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace DevFest.Api.Extensions;

public static class InfraInjection
{
    public static IServiceCollection AddInfraServices(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        services.Configure<StorageOptions>(config.GetSection(StorageOptions.SectionName));
        services.AddHttpContextAccessor();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        var storageProvider = config.GetValue("Storage:Provider", "Local");
        if (storageProvider.Equals("Local", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<LocalFileStorage>(sp => new LocalFileStorage(
                sp.GetRequiredService<IOptions<StorageOptions>>(),
                sp.GetRequiredService<IOptions<JwtOptions>>(),
                sp.GetRequiredService<IWebHostEnvironment>().ContentRootPath,
                () =>
                {
                    var request = sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request
                                  ?? throw new InvalidOperationException("An active HTTP request is required to create local storage URLs.");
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
        services.AddSingleton<IPushSender, LogPushSender>();
        services.AddSingleton<IReminderLedger, ReminderLedger>();

        services.AddSingleton<ChannelPushQueue>();
        services.AddSingleton<IPushQueue>(sp => sp.GetRequiredService<ChannelPushQueue>());

        services.AddScoped<IEventPublisher, InProcessEventPublisher>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IQuestRepository, QuestRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<IEventChecker, EventChecker>();
        services.AddScoped<IMediaChecker, MediaChecker>();
        services.AddScoped<IXpBarRepository, XpBarRepository>();
        services.AddScoped<IXpLedgerRepository, XpLedgerRepository>();
        services.AddScoped<IMediaRepository, MediaRepository>();
        services.AddScoped<IDeviceTokenRepository, DeviceTokenRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IScheduledAnnouncementRepository, ScheduledAnnouncementRepository>();
        services.AddScoped<IDeadlineSource, DeadlineSource>();

        return services;
    }
}
