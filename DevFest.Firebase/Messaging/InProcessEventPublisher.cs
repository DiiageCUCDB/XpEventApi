using DatabaseExtensions.Application.Common;
using DatabaseExtensions.Domain.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DatabaseExtensions.Infrastructure.Messaging;

/// <summary>
/// In-process fan-out to all <see cref="IDomainEventHandler"/> registrations. Replacing this with a
/// broker publisher is the only change needed to make the side effects cross-service.
/// </summary>
public sealed class InProcessEventPublisher(
    IServiceProvider services,
    ILogger<InProcessEventPublisher> logger) : IEventPublisher
{
    public async Task PublishAsync(IReadOnlyCollection<DomainEvent> events, CancellationToken ct = default)
    {
        // Resolved lazily (not in the constructor): handlers may depend on this publisher (e.g. AwardXp).
        var handlers = services.GetServices<IDomainEventHandler>();

        foreach (var domainEvent in events)
        {
            foreach (var handler in handlers.Where(h => h.EventType.IsInstanceOfType(domainEvent)))
            {
                try
                {
                    await handler.HandleAsync(domainEvent, ct);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Domain event handler {Handler} failed for {Event}",
                        handler.GetType().Name, domainEvent.Name);
                }
            }
        }
    }
}
