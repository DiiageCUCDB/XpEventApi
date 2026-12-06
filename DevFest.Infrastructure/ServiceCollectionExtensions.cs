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
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DevFest.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDatabase(config);
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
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
