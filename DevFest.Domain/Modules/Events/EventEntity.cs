using DatabaseExtensions.Domain.Common;

namespace DatabaseExtensions.Domain.Modules.Events;

public enum EventStatus
{
    DRAFT,
    PUBLISHED,
}

public sealed record EventCreated(Guid EventId, string Title, int XpTarget, DateTimeOffset OccurredAt)
    : DomainEvent("events.created", OccurredAt);

public sealed record EventUpdated(Guid EventId, string Title, int XpTarget, DateTimeOffset OccurredAt)
    : DomainEvent("events.updated", OccurredAt);

public sealed record EventPublished(Guid EventId, string Title, DateTimeOffset OccurredAt)
    : DomainEvent("events.published", OccurredAt);

public sealed class EventNotFoundError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Event {id} not found");

public sealed class InvalidEventError(string message)
    : DomainError(DomainErrorKind.Invalid, message);

public sealed record EventPatch(
    string? Title = null,
    string? Description = null,
    string? Location = null,
    DateTimeOffset? StartsAt = null,
    DateTimeOffset? EndsAt = null,
    int? XpTarget = null);

public sealed class EventEntity
{
    private readonly List<DomainEvent> _pending = [];

    public Guid Id { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? Location { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }
    public int XpTarget { get; private set; }
    public EventStatus Status { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private EventEntity() { }

    public static EventEntity Reconstitute(Guid id, string title, string? description, string? location,
        DateTimeOffset startsAt, DateTimeOffset endsAt, int xpTarget, EventStatus status,
        Guid createdBy, DateTimeOffset createdAt) =>
        new()
        {
            Id = id,
            Title = title,
            Description = description,
            Location = location,
            StartsAt = startsAt,
            EndsAt = endsAt,
            XpTarget = xpTarget,
            Status = status,
            CreatedBy = createdBy,
            CreatedAt = createdAt,
        };

    public static EventEntity Create(Guid id, string title, string? description, string? location,
        DateTimeOffset startsAt, DateTimeOffset endsAt, int xpTarget, Guid createdBy, DateTimeOffset now)
    {
        Validate(title, startsAt, endsAt, xpTarget);
        var e = new EventEntity
        {
            Id = id,
            Title = title.Trim(),
            Description = description,
            Location = location,
            StartsAt = startsAt,
            EndsAt = endsAt,
            XpTarget = xpTarget,
            Status = EventStatus.DRAFT,
            CreatedBy = createdBy,
            CreatedAt = now,
        };
        e._pending.Add(new EventCreated(e.Id, e.Title, e.XpTarget, now));
        return e;
    }

    public void Update(EventPatch patch, DateTimeOffset now)
    {
        var title = patch.Title ?? Title;
        var description = patch.Description ?? Description;
        var location = patch.Location ?? Location;
        var startsAt = patch.StartsAt ?? StartsAt;
        var endsAt = patch.EndsAt ?? EndsAt;
        var xpTarget = patch.XpTarget ?? XpTarget;

        Validate(title, startsAt, endsAt, xpTarget);

        Title = title.Trim();
        Description = description;
        Location = location;
        StartsAt = startsAt;
        EndsAt = endsAt;
        XpTarget = xpTarget;
        _pending.Add(new EventUpdated(Id, Title, XpTarget, now));
    }

    public void Publish(DateTimeOffset now)
    {
        if (Status == EventStatus.PUBLISHED) return;
        Status = EventStatus.PUBLISHED;
        _pending.Add(new EventPublished(Id, Title, now));
    }

    public bool IsVisibleTo(bool isOrganizer) => isOrganizer || Status == EventStatus.PUBLISHED;

    public IReadOnlyList<DomainEvent> PullEvents()
    {
        var events = _pending.ToArray();
        _pending.Clear();
        return events;
    }

    private static void Validate(string title, DateTimeOffset startsAt, DateTimeOffset endsAt, int xpTarget)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new InvalidEventError("Title is required");
        if (endsAt <= startsAt) throw new InvalidEventError("The event must end after it starts");
        if (xpTarget <= 0) throw new InvalidEventError("XP target must be a positive integer");
    }
}
