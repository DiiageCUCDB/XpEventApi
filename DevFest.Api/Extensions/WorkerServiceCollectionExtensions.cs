using DevFest.Api.Workers;

namespace DevFest.Api.Extensions;

public static class WorkerServiceCollectionExtensions
{
    /// <summary>Registers the background loops (push delivery, reminders) unless "Workers:Enabled" is false.</summary>
    public static IServiceCollection AddWorkers(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<WorkerOptions>(configuration.GetSection(WorkerOptions.SectionName));

        if (configuration.GetValue("Workers:Enabled", true))
        {
            services.AddHostedService<PushWorker>();
            services.AddHostedService<ReminderWorker>();
        }

        return services;
    }
}
