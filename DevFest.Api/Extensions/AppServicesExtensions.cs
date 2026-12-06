using DevFest.Application.Configuration;
using DevFest.Application.Interfaces;
using DevFest.Application.Services;

namespace DevFest.Api.Extensions;

public static class AppServicesExtensions
{
    /// <summary>Registers the application tier: services (scoped, they use the request DbContext) and their options.</summary>
    public static IServiceCollection AddAppServices(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<AuthOptions>(config.GetSection(AuthOptions.SectionName));
        services.Configure<ReminderOptions>(config.GetSection(ReminderOptions.SectionName));

        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IQuestService, QuestService>();
        services.AddScoped<IXpService, XpService>();
        services.AddScoped<IMediaService, MediaService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IReminderService, ReminderService>();

        return services;
    }
}
