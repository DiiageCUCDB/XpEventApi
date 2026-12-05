using DatabaseExtensions.Domain.Common;

namespace DatabaseExtensions.Domain.Modules.Xp;

public enum XpSourceType
{
    SUBMISSION,
    MANUAL,
}

public sealed class InvalidXpAmountError()
    : DomainError(DomainErrorKind.Invalid, "XP amount must be a non-zero integer");

public sealed class XpBarNotFoundError(Guid eventId)
    : DomainError(DomainErrorKind.NotFound, $"No XP bar configured for event {eventId}");

public sealed class InvalidXpBarError()
    : DomainError(DomainErrorKind.Invalid, "XP bar target must be a positive integer");

public sealed class XpBar
{
    public Guid EventId { get; private set; }
    public string Title { get; private set; } = null!;
    public int Target { get; private set; }

    private XpBar() { }

    public XpBar(Guid eventId, string title, int target)
    {
        if (target <= 0) throw new InvalidXpBarError();
        EventId = eventId;
        Title = title;
        Target = target;
    }

    public static XpBar Reconstitute(Guid eventId, string title, int target) =>
        new() { EventId = eventId, Title = title, Target = target };

    public void ChangeTarget(int target)
    {
        if (target <= 0) throw new InvalidXpBarError();
        Target = target;
    }

    public XpProgress Progress(int total) => new(total, Target);
}

public sealed class XpProgress
{
    public int Total { get; }
    public int Target { get; }

    public XpProgress(int total, int target)
    {
        Total = total;
        Target = target;
    }

    public int Percent => Math.Max(0, Math.Min(100, (int)Math.Round((double)Total / Target * 100)));
    public bool Unlocked => Total >= Target;
}

public sealed class XpTransaction
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid EventId { get; private set; }
    public int Amount { get; private set; }
    public string Reason { get; private set; } = null!;
    public XpSourceType SourceType { get; private set; }
    public Guid SourceId { get; private set; }
    public Guid? AwardedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private XpTransaction() { }

    public static XpTransaction Create(Guid id, Guid userId, Guid eventId, int amount, string reason,
        XpSourceType sourceType, Guid sourceId, Guid? awardedBy, DateTimeOffset now)
    {
        if (amount == 0) throw new InvalidXpAmountError();
        return new XpTransaction
        {
            Id = id,
            UserId = userId,
            EventId = eventId,
            Amount = amount,
            Reason = reason,
            SourceType = sourceType,
            SourceId = sourceId,
            AwardedBy = awardedBy,
            CreatedAt = now,
        };
    }

    public static XpTransaction Reconstitute(Guid id, Guid userId, Guid eventId, int amount, string reason,
        XpSourceType sourceType, Guid sourceId, Guid? awardedBy, DateTimeOffset createdAt) =>
        new()
        {
            Id = id,
            UserId = userId,
            EventId = eventId,
            Amount = amount,
            Reason = reason,
            SourceType = sourceType,
            SourceId = sourceId,
            AwardedBy = awardedBy,
            CreatedAt = createdAt,
        };
}

public sealed record XpAwarded(
    Guid UserId,
    Guid EventId,
    int Amount,
    string Reason,
    int NewTotal,
    DateTimeOffset OccurredAt) : DomainEvent("xp.awarded", OccurredAt);
