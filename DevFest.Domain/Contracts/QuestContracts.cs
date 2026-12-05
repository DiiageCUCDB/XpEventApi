using System.ComponentModel.DataAnnotations;
using DatabaseExtensions.Application.Modules.Quests;
using DatabaseExtensions.Domain.Modules.Quests;

namespace DatabaseExtensions.Api.Contracts;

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
    DateTimeOffset CreatedAt)
{
    public static QuestResponse From(Quest quest) => new(
        quest.Id, quest.EventId, quest.Title, quest.Description, quest.XpReward, quest.Deadline,
        quest.RequiresMedia, quest.CreatedAt);
}

public sealed record QuestSubmissionSummaryResponse(Guid Id, string Status, string? RejectionReason);

public sealed record EventQuestResponse(
    Guid Id,
    string Title,
    string? Description,
    int XpReward,
    DateTimeOffset? Deadline,
    bool RequiresMedia,
    QuestSubmissionSummaryResponse? Submission)
{
    public static EventQuestResponse From(EventQuestItem item) => new(
        item.Id, item.Title, item.Description, item.XpReward, item.Deadline, item.RequiresMedia,
        item.Submission is null
            ? null
            : new QuestSubmissionSummaryResponse(item.Submission.Id, item.Submission.Status.ToString(),
                item.Submission.RejectionReason));
}

public sealed record SubmissionResponse(
    Guid Id,
    Guid UserId,
    Guid QuestId,
    string Status,
    IReadOnlyList<Guid> MediaIds,
    string? Comment,
    DateTimeOffset SubmittedAt)
{
    public static SubmissionResponse From(SubmissionListItem item) => new(
        item.Id, item.UserId, item.QuestId, item.Status.ToString(), item.MediaIds, item.Comment, item.SubmittedAt);
}
