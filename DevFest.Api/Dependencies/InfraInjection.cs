using DatabaseExtensions.Application.Common;
using DatabaseExtensions.Application.Modules.Events;
using DatabaseExtensions.Application.Modules.Identity;
using DatabaseExtensions.Application.Modules.Media;
using DatabaseExtensions.Application.Modules.Notifications;
using DatabaseExtensions.Application.Modules.Quests;
using DatabaseExtensions.Application.Modules.Xp;
using DatabaseExtensions.Infrastructure.Messaging;
using DatabaseExtensions.Infrastructure.Modules.Events;
using DatabaseExtensions.Infrastructure.Modules.Identity;
using DatabaseExtensions.Infrastructure.Modules.Media;
using DatabaseExtensions.Infrastructure.Modules.Notifications;
using DatabaseExtensions.Infrastructure.Modules.Quests;
using DatabaseExtensions.Infrastructure.Modules.Xp;
using DatabaseExtensions.Infrastructure.Security;
using DatabaseExtensions.Infrastructure.Storage;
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
