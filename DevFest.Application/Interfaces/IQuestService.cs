using DevFest.Domain.Dto;
using DevFest.Domain.Enums;

namespace DevFest.Application.Interfaces;

public interface IQuestService
{
    Task<QuestResponse> CreateAsync(Guid eventId, CreateQuestRequest request, CancellationToken ct = default);

    /// <summary>The student's checklist: every quest of the event with the status of their latest submission.</summary>
    Task<IReadOnlyList<EventQuestResponse>> ListForEventAsync(Guid eventId, Guid userId, CancellationToken ct = default);

    /// <summary>Organizer dashboard, e.g. everything still waiting for review.</summary>
    Task<IReadOnlyList<SubmissionResponse>> ListSubmissionsAsync(Guid eventId, SubmissionStatus? status, int? limit,
        CancellationToken ct = default);

    Task<SubmitDeliverableResponse> SubmitAsync(Guid userId, Guid questId, SubmitDeliverableRequest request,
        CancellationToken ct = default);

    Task ReviewAsync(Guid submissionId, Guid reviewerId, ReviewSubmissionRequest request, CancellationToken ct = default);
}
