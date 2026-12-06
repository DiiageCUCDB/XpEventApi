using DevFest.Application.Modules.Notifications;
using DevFest.Firebase.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace DevFest.Firebase;

public static class FirebaseServiceCollectionExtensions
{
    public static IServiceCollection AddFirebase(this IServiceCollection services)
    {
        services.AddSingleton<IPushSender, LogPushSender>();
        services.AddSingleton<ChannelPushQueue>();
        services.AddSingleton<IPushQueue>(sp => sp.GetRequiredService<ChannelPushQueue>());
        return services;
    }
}