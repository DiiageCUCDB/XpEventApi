using DatabaseExtensions.Domain.Common;

namespace DatabaseExtensions.Domain.Modules.Quests;

public sealed class Quest
{
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public string Title { get; private set; } = null!;
    public int XpReward { get; private set; }
    public DateTimeOffset? Deadline { get; private set; }
    public bool RequiresMedia { get; private set; }
    public string? Description { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Quest() { }

    public static Quest Create(Guid id, Guid eventId, string title, string? description,
        int xpReward, DateTimeOffset? deadline, bool requiresMedia, DateTimeOffset? now = null)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainError(DomainErrorKind.Invalid, "Quest title is required");
        if (xpReward <= 0) throw new DomainError(DomainErrorKind.Invalid, "Quest XP reward must be a positive integer");

        return new Quest
        {
            Id = id,
            EventId = eventId,
            Title = title.Trim(),
            Description = description,
            XpReward = xpReward,
            Deadline = deadline,
            RequiresMedia = requiresMedia,
            CreatedAt = now ?? DateTimeOffset.UtcNow,
        };
    }

    public static Quest Reconstitute(Guid id, Guid eventId, string title, string? description, int xpReward,
        DateTimeOffset? deadline, bool requiresMedia, DateTimeOffset createdAt) =>
        new()
        {
            Id = id,
            EventId = eventId,
            Title = title,
            Description = description,
            XpReward = xpReward,
            Deadline = deadline,
            RequiresMedia = requiresMedia,
            CreatedAt = createdAt,
        };

    public bool AcceptsSubmissionAt(DateTimeOffset now) => Deadline is null || now <= Deadline;
}

public sealed class QuestNotFoundError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Quest {id} not found");

public sealed class SubmissionNotFoundError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Submission {id} not found");

public sealed class QuestClosedError()
    : DomainError(DomainErrorKind.Invalid, "The deadline for this quest has passed");

public sealed class MediaRequiredError()
    : DomainError(DomainErrorKind.Invalid, "This quest requires at least one file or video");

public sealed class AlreadySubmittedError()
    : DomainError(DomainErrorKind.Conflict, "You already have an active submission for this quest");

public sealed class InvalidTransitionError(string from, string to)
    : DomainError(DomainErrorKind.Conflict, $"Cannot go from {from} to {to}");

public sealed class InvalidMediaError(IEnumerable<Guid> ids)
    : DomainError(DomainErrorKind.Invalid,
        $"These files are unknown, not yours, or not confirmed: {string.Join(", ", ids)}");

public sealed class EventNotFoundForQuestError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Event {id} not found");
