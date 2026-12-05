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
using DevFest.Infrastructure.Messaging;
using DevFest.Infrastructure.Storage;

namespace DevFest.Api.Extensions;

public static class InfraInjection
{
    public static IServiceCollection AddInfraServices(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        services.Configure<StorageOptions>(config.GetSection(StorageOptions.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddSingleton<S3FileStorage>();
        services.AddSingleton<IFileStorage>(sp => sp.GetRequiredService<S3FileStorage>());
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

        services.AddHostedService<StorageInitializer>();

        return services;
    }
}
