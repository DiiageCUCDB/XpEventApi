using DevFest.Application.Interfaces;
using DevFest.Firebase.Interfaces;

namespace DevFest.Api.Workers;

/// <summary>Drains the push queue so HTTP requests never wait for the push provider.</summary>
public sealed class PushWorker(IPushQueue queue, IServiceScopeFactory scopes, ILogger<PushWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
                await notifications.DeliverPushAsync(job, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Push delivery failed");
            }
        }
    }
}
