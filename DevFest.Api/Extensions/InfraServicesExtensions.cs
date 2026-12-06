using DevFest.Infrastructure.Interfaces;
using DevFest.Infrastructure.Repositories;
using DevFest.Infrastructure.Security;

namespace DevFest.Api.Extensions;

public static class InfraServicesExtensions
{
    /// <summary>Registers repositories (scoped) and security services.</summary>
    public static IServiceCollection AddInfraServices(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IQuestRepository, QuestRepository>();
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<IXpRepository, XpRepository>();
        services.AddScoped<IMediaRepository, MediaRepository>();
        services.AddScoped<IDeviceTokenRepository, DeviceTokenRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IScheduledAnnouncementRepository, ScheduledAnnouncementRepository>();

        return services;
    }
}
