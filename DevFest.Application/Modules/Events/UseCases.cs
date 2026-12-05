using DatabaseExtensions.Application.Common;
using DatabaseExtensions.Domain.Modules.Events;

namespace DatabaseExtensions.Application.Modules.Events;

public sealed record CreateEventCommand(
    Guid CreatedBy,
    string Title,
    string? Description,
    string? Location,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int XpTarget,
    DateTimeOffset? Now = null);

public sealed class CreateEvent(IEventRepository events, IEventPublisher bus)
{
    public async Task<EventEntity> ExecuteAsync(CreateEventCommand input, CancellationToken ct = default)
    {
        var @event = EventEntity.Create(
            Guid.NewGuid(), input.Title, input.Description, input.Location,
            input.StartsAt, input.EndsAt, input.XpTarget, input.CreatedBy,
            input.Now ?? DateTimeOffset.UtcNow);

        await events.SaveAsync(@event, ct);
        await bus.PublishAsync(@event.PullEvents(), ct);
        return @event;
    }
}

public sealed record UpdateEventCommand(Guid EventId, EventPatch Patch, DateTimeOffset? Now = null);

public sealed class UpdateEvent(IEventRepository events, IEventPublisher bus)
{
    public async Task<EventEntity> ExecuteAsync(UpdateEventCommand input, CancellationToken ct = default)
    {
        var @event = await events.FindByIdAsync(input.EventId, ct) ?? throw new EventNotFoundError(input.EventId);
        @event.Update(input.Patch, input.Now ?? DateTimeOffset.UtcNow);
        await events.SaveAsync(@event, ct);
        await bus.PublishAsync(@event.PullEvents(), ct);
        return @event;
    }
}

public sealed record PublishEventCommand(Guid EventId, DateTimeOffset? Now = null);

public sealed class PublishEvent(IEventRepository events, IEventPublisher bus)
{
    public async Task<EventEntity> ExecuteAsync(PublishEventCommand input, CancellationToken ct = default)
    {
        var @event = await events.FindByIdAsync(input.EventId, ct) ?? throw new EventNotFoundError(input.EventId);
        @event.Publish(input.Now ?? DateTimeOffset.UtcNow);
        await events.SaveAsync(@event, ct);
        await bus.PublishAsync(@event.PullEvents(), ct);
        return @event;
    }
}

public sealed class ListEvents(IEventRepository events)
{
    /// <summary>Students only see published events; organizers see drafts too.</summary>
    public Task<IReadOnlyList<EventEntity>> ExecuteAsync(bool isOrganizer, CancellationToken ct = default) =>
        events.FindAllAsync(!isOrganizer, ct);
}

public sealed record GetEventQuery(Guid EventId, bool IsOrganizer);

public sealed class GetEvent(IEventRepository events)
{
    public async Task<EventEntity> ExecuteAsync(GetEventQuery input, CancellationToken ct = default)
    {
        var @event = await events.FindByIdAsync(input.EventId, ct);
        // A draft looks like "not found" to students: don't leak its existence.
        if (@event is null || !@event.IsVisibleTo(input.IsOrganizer)) throw new EventNotFoundError(input.EventId);
        return @event;
    }
}

public sealed class EventExists(IEventRepository events)
{
    public async Task<bool> ExecuteAsync(Guid eventId, CancellationToken ct = default) =>
        await events.FindByIdAsync(eventId, ct) is not null;
}

public sealed class FilterPublishedEvents(IEventRepository events)
{
    public async Task<IReadOnlySet<Guid>> ExecuteAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken ct = default)
    {
        if (eventIds.Count == 0) return new HashSet<Guid>();
        var wanted = eventIds.ToHashSet();
        var published = await events.FindAllAsync(true, ct);
        return published.Select(e => e.Id).Where(wanted.Contains).ToHashSet();
    }
}
