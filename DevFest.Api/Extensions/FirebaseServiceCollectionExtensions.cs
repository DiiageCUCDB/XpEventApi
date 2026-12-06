using DevFest.Firebase.Client;
using DevFest.Firebase.Interfaces;
using DevFest.Firebase.Queue;

namespace DevFest.Api.Extensions;

public static class FirebaseServiceCollectionExtensions
{
    /// <summary>Registers the push queue and the push sender (currently the logging stub).</summary>
    public static IServiceCollection AddFirebase(this IServiceCollection services)
    {
        services.AddSingleton<IPushQueue, ChannelPushQueue>();
        services.AddSingleton<IPushSender, LogPushSender>();
        return services;
    }
}
