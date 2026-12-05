using DatabaseExtensions.Application.Common;
using DatabaseExtensions.Domain.Modules.Events;
using DatabaseExtensions.Domain.Modules.Quests;
using DatabaseExtensions.Domain.Modules.Xp;
using Microsoft.Extensions.Logging;

namespace DatabaseExtensions.Application.Modules.Xp;

/// <summary>Creates the XP bar when an event is created.</summary>
public sealed class EventCreatedXpHandler(UpsertXpBar bars, ILogger<EventCreatedXpHandler> logger)
    : DomainEventHandler<EventCreated>
{
    public override Task HandleAsync(EventCreated domainEvent, CancellationToken ct = default) =>
        HandlerSupport.TryAsync(logger, "create XP bar", domainEvent.EventId.ToString(),
            () => bars.ExecuteAsync(new UpsertXpBarCommand(domainEvent.EventId, domainEvent.Title, domainEvent.XpTarget), ct));
}

/// <summary>Keeps the XP bar target in sync when the event target changes.</summary>
public sealed class EventUpdatedXpHandler(UpsertXpBar bars, ILogger<EventUpdatedXpHandler> logger)
    : DomainEventHandler<EventUpdated>
{
    public override Task HandleAsync(EventUpdated domainEvent, CancellationToken ct = default) =>
        HandlerSupport.TryAsync(logger, "update XP bar", domainEvent.EventId.ToString(),
            () => bars.ExecuteAsync(new UpsertXpBarCommand(domainEvent.EventId, domainEvent.Title, domainEvent.XpTarget), ct));
}

public sealed class SubmissionValidatedXpHandler(AwardXp awardXp, ILogger<SubmissionValidatedXpHandler> logger)
    : DomainEventHandler<SubmissionValidated>
{
    public override Task HandleAsync(SubmissionValidated domainEvent, CancellationToken ct = default) =>
        HandlerSupport.TryAsync(logger, "award quest XP", domainEvent.SubmissionId.ToString(),
            () => awardXp.ExecuteAsync(new AwardXpCommand(
                domainEvent.EventId,
                domainEvent.UserId,
                domainEvent.Xp,
                "Quest validated",
                XpSourceType.SUBMISSION,
                domainEvent.SubmissionId,
                Now: domainEvent.OccurredAt), ct));
}

internal static class HandlerSupport
{
    public static async Task TryAsync(ILogger logger, string action, string id, Func<Task> run)
    {
        try
        {
            await run();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not {Action} for {Id}", action, id);
        }
    }
}
