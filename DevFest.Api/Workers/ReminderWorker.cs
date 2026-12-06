using DevFest.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace DevFest.Api.Workers;

/// <summary>Periodically sends due scheduled announcements and deadline reminders.</summary>
public sealed class ReminderWorker(IServiceScopeFactory scopes, IOptions<WorkerOptions> options) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        await Task.Delay(TimeSpan.FromSeconds(settings.ReminderStartupDelaySeconds), stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, settings.ReminderIntervalSeconds)));
        do
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IReminderService>().RunTickAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
