using DevFest.Domain.Enums;
using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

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
