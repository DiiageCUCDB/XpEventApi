using System.ComponentModel.DataAnnotations;

namespace DevFest.Domain.Dto;

public sealed record CreateQuestRequest(
    [Required, MinLength(1), MaxLength(120)] string Title,
    [MaxLength(2000)] string? Description,
    [Range(1, 100)] int XpReward,
    DateTimeOffset? Deadline,
    bool? RequiresMedia);

public sealed record SubmitDeliverableRequest(
    [Required, MaxLength(10)] IReadOnlyList<Guid> MediaIds,
    [MaxLength(1000)] string? Comment);

public sealed record ReviewSubmissionRequest(
    bool Approved,
    [MaxLength(500)] string? Reason);

public sealed record SubmitDeliverableResponse(Guid SubmissionId);

public sealed record QuestResponse(
    Guid Id,
    Guid EventId,
    string Title,
    string? Description,
    int XpReward,
    DateTimeOffset? Deadline,
    bool RequiresMedia,
    DateTimeOffset CreatedAt);

public sealed record QuestSubmissionSummaryResponse(Guid Id, string Status, string? RejectionReason);

public sealed record EventQuestResponse(
    Guid Id,
    string Title,
    string? Description,
    int XpReward,
    DateTimeOffset? Deadline,
    bool RequiresMedia,
    QuestSubmissionSummaryResponse? Submission);

public sealed record SubmissionResponse(
    Guid Id,
    Guid UserId,
    Guid QuestId,
    string Status,
    IReadOnlyList<Guid> MediaIds,
    string? Comment,
    DateTimeOffset SubmittedAt);
