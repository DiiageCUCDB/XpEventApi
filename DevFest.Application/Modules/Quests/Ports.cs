using DatabaseExtensions.Domain.Modules.Quests;

namespace DatabaseExtensions.Application.Modules.Quests;

public interface IQuestRepository
{
    Task<Quest?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Quest>> ListByEventAsync(Guid eventId, CancellationToken ct = default);

    /// <summary>Quests whose deadline is in (from, to].</summary>
    Task<IReadOnlyList<Quest>> ListWithDeadlineBetweenAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default);
    Task SaveAsync(Quest quest, CancellationToken ct = default);
}

public interface ISubmissionRepository
{
    Task<Submission?> FindByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>SUBMITTED or VALIDATED (a REJECTED one can be resubmitted).</summary>
    Task<Submission?> FindActiveByUserAndQuestAsync(Guid userId, Guid questId, CancellationToken ct = default);
    Task<IReadOnlyList<Submission>> ListByUserAndEventAsync(Guid userId, Guid eventId, CancellationToken ct = default);
    Task<IReadOnlyList<Submission>> ListByEventAsync(Guid eventId, SubmissionStatus? status, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> UserIdsWithActiveSubmissionAsync(Guid questId, CancellationToken ct = default);
    Task SaveAsync(Submission submission, CancellationToken ct = default);
}

public interface IEventChecker
{
    Task<bool> ExistsAsync(Guid eventId, CancellationToken ct = default);
    Task<IReadOnlySet<Guid>> PublishedAmongAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken ct = default);
}

public interface IMediaChecker
{
    /// <summary>Ids that are unknown, not owned by <paramref name="ownerId"/>, or not yet confirmed.</summary>
    Task<IReadOnlyList<Guid>> FindInvalidAsync(Guid ownerId, IReadOnlyCollection<Guid> mediaIds, CancellationToken ct = default);
}

public sealed record DueQuest(Guid QuestId, Guid EventId, string Title, DateTimeOffset Deadline);
