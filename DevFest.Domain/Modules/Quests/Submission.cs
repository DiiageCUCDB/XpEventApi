using DatabaseExtensions.Domain.Common;

namespace DatabaseExtensions.Domain.Modules.Quests;

public enum SubmissionStatus
{
    SUBMITTED,
    VALIDATED,
    REJECTED,
}

public sealed record SubmissionValidated(
    Guid SubmissionId,
    Guid UserId,
    Guid EventId,
    Guid QuestId,
    int Xp,
    DateTimeOffset OccurredAt) : DomainEvent("quests.submission_validated", OccurredAt);

public sealed record SubmissionRejected(
    Guid SubmissionId,
    Guid UserId,
    Guid EventId,
    Guid QuestId,
    string Reason,
    DateTimeOffset OccurredAt) : DomainEvent("quests.submission_rejected", OccurredAt);

public sealed class Submission
{
    private readonly List<DomainEvent> _pending = [];

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid QuestId { get; private set; }
    public Guid EventId { get; private set; }
    public SubmissionStatus Status { get; private set; }
    public List<Guid> MediaIds { get; private set; } = [];
    public string? Comment { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }

    private Submission() { }

    public static Submission Reconstitute(Guid id, Guid userId, Guid questId, Guid eventId,
        SubmissionStatus status, List<Guid> mediaIds, string? comment, string? rejectionReason,
        Guid? reviewedBy, DateTimeOffset submittedAt, DateTimeOffset? reviewedAt) =>
        new()
        {
            Id = id,
            UserId = userId,
            QuestId = questId,
            EventId = eventId,
            Status = status,
            MediaIds = [.. mediaIds],
            Comment = comment,
            RejectionReason = rejectionReason,
            ReviewedBy = reviewedBy,
            SubmittedAt = submittedAt,
            ReviewedAt = reviewedAt,
        };

    public static Submission Submit(Guid id, Guid userId, Quest quest, IReadOnlyCollection<Guid> mediaIds,
        string? comment, DateTimeOffset now)
    {
        if (!quest.AcceptsSubmissionAt(now)) throw new QuestClosedError();
        if (quest.RequiresMedia && mediaIds.Count == 0) throw new MediaRequiredError();

        return new Submission
        {
            Id = id,
            UserId = userId,
            QuestId = quest.Id,
            EventId = quest.EventId,
            Status = SubmissionStatus.SUBMITTED,
            MediaIds = [.. mediaIds],
            Comment = comment,
            SubmittedAt = now,
        };
    }

    public void Approve(Guid reviewerId, int xp, DateTimeOffset now)
    {
        AssertPending(SubmissionStatus.VALIDATED);
        Status = SubmissionStatus.VALIDATED;
        ReviewedBy = reviewerId;
        ReviewedAt = now;
        _pending.Add(new SubmissionValidated(Id, UserId, EventId, QuestId, xp, now));
    }

    public void Reject(Guid reviewerId, string reason, DateTimeOffset now)
    {
        AssertPending(SubmissionStatus.REJECTED);
        Status = SubmissionStatus.REJECTED;
        RejectionReason = reason;
        ReviewedBy = reviewerId;
        ReviewedAt = now;
        _pending.Add(new SubmissionRejected(Id, UserId, EventId, QuestId, reason, now));
    }

    public IReadOnlyList<DomainEvent> PullEvents()
    {
        var events = _pending.ToArray();
        _pending.Clear();
        return events;
    }

    private void AssertPending(SubmissionStatus to)
    {
        if (Status != SubmissionStatus.SUBMITTED) throw new InvalidTransitionError(Status.ToString(), to.ToString());
    }
}
