using DevFest.Application.Common;
using DevFest.Application.Interfaces;
using DevFest.Application.Mappings;
using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using DevFest.Domain.Exceptions;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.Extensions.Logging;

namespace DevFest.Application.Services;

public sealed class EventService(
    IEventRepository events,
    IXpService xp,
    INotificationService notifications,
    TimeProvider clock,
    ILogger<EventService> logger) : IEventService
{
    public async Task<EventResponse> CreateAsync(Guid createdBy, CreateEventRequest request,
        CancellationToken ct = default)
    {
        Validate(request.Title, request.StartsAt, request.EndsAt, request.XpTarget);

        var @event = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description,
            Location = request.Location,
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            XpTarget = request.XpTarget,
            Status = EventStatus.DRAFT,
            CreatedBy = createdBy,
            CreatedAt = clock.GetUtcNow(),
        };

        await events.SaveAsync(@event, ct);
        await SyncXpBarAsync(@event, ct);
        return @event.ToResponse();
    }

    public async Task<EventResponse> UpdateAsync(Guid id, UpdateEventRequest request, CancellationToken ct = default)
    {
        var @event = await events.FindByIdAsync(id, ct) ?? throw new EventNotFoundError(id);

        var title = request.Title ?? @event.Title;
        var startsAt = request.StartsAt ?? @event.StartsAt;
        var endsAt = request.EndsAt ?? @event.EndsAt;
        var xpTarget = request.XpTarget ?? @event.XpTarget;
        Validate(title, startsAt, endsAt, xpTarget);

        @event.Title = title.Trim();
        @event.Description = request.Description ?? @event.Description;
        @event.Location = request.Location ?? @event.Location;
        @event.StartsAt = startsAt;
        @event.EndsAt = endsAt;
        @event.XpTarget = xpTarget;

        await events.SaveAsync(@event, ct);
        await SyncXpBarAsync(@event, ct);
        return @event.ToResponse();
    }

    public async Task<EventResponse> PublishAsync(Guid id, CancellationToken ct = default)
    {
        var @event = await events.FindByIdAsync(id, ct) ?? throw new EventNotFoundError(id);
        if (@event.Status == EventStatus.PUBLISHED) return @event.ToResponse();

        @event.Status = EventStatus.PUBLISHED;
        await events.SaveAsync(@event, ct);

        await Safe.RunAsync(logger, "announce publication", @event.Id.ToString(), () =>
            notifications.SendAnnouncementAsync("Nouvel événement", @event.Title,
                new Dictionary<string, string> { ["eventId"] = @event.Id.ToString() }, ct));

        return @event.ToResponse();
    }

    public async Task<IReadOnlyList<EventResponse>> ListAsync(bool isOrganizer, CancellationToken ct = default) =>
        (await events.FindAllAsync(!isOrganizer, ct)).Select(e => e.ToResponse()).ToList();

    public async Task<EventResponse> GetAsync(Guid id, bool isOrganizer, CancellationToken ct = default)
    {
        var @event = await events.FindByIdAsync(id, ct);
        if (@event is null || (!isOrganizer && @event.Status != EventStatus.PUBLISHED))
            throw new EventNotFoundError(id);
        return @event.ToResponse();
    }

    private Task SyncXpBarAsync(Event @event, CancellationToken ct) =>
        Safe.RunAsync(logger, "sync XP bar", @event.Id.ToString(),
            () => xp.UpsertBarAsync(@event.Id, @event.Title, @event.XpTarget, ct));

    private static void Validate(string title, DateTimeOffset startsAt, DateTimeOffset endsAt, int xpTarget)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new InvalidEventError("Title is required");
        if (endsAt <= startsAt) throw new InvalidEventError("The event must end after it starts");
        if (xpTarget <= 0) throw new InvalidEventError("XP target must be a positive integer");
    }
}
