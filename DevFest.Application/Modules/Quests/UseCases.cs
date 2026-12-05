using DatabaseExtensions.Application.Common;
using DatabaseExtensions.Domain.Modules.Quests;

namespace DatabaseExtensions.Application.Modules.Quests;

public sealed record CreateQuestCommand(Guid EventId, string Title, string? Description, int XpReward,
    DateTimeOffset? Deadline, bool RequiresMedia, DateTimeOffset? Now = null);

public sealed class CreateQuest(IQuestRepository quests, IEventChecker events)
{
    public async Task<Quest> ExecuteAsync(CreateQuestCommand input, CancellationToken ct = default)
    {
        if (!await events.ExistsAsync(input.EventId, ct)) throw new EventNotFoundForQuestError(input.EventId);
        var quest = Quest.Create(Guid.NewGuid(), input.EventId, input.Title, input.Description,
            input.XpReward, input.Deadline, input.RequiresMedia, input.Now);
        await quests.SaveAsync(quest, ct);
        return quest;
    }
}

public sealed record QuestSubmissionSummary(Guid Id, SubmissionStatus Status, string? RejectionReason);

public sealed record EventQuestItem(Guid Id, string Title, string? Description, int XpReward,
    DateTimeOffset? Deadline, bool RequiresMedia, QuestSubmissionSummary? Submission);

public sealed record ListEventQuestsQuery(Guid EventId, Guid UserId);

public sealed class ListEventQuests(IQuestRepository quests, ISubmissionRepository submissions)
{
    /// <summary>The student's checklist: every quest of the event with the status of their latest submission.</summary>
    public async Task<IReadOnlyList<EventQuestItem>> ExecuteAsync(ListEventQuestsQuery input, CancellationToken ct = default)
    {
        // Sequential on purpose: both repositories share the request-scoped DbContext.
        var questList = await quests.ListByEventAsync(input.EventId, ct);
        var mine = await submissions.ListByUserAndEventAsync(input.UserId, input.EventId, ct);

        var latest = new Dictionary<Guid, Submission>();
        foreach (var s in mine) latest.TryAdd(s.QuestId, s);

        return questList.Select(q =>
        {
            var s = latest.GetValueOrDefault(q.Id);
            return new EventQuestItem(q.Id, q.Title, q.Description, q.XpReward, q.Deadline, q.RequiresMedia,
                s is null ? null : new QuestSubmissionSummary(s.Id, s.Status, s.RejectionReason));
        }).ToList();
    }
}

public sealed record SubmissionListItem(Guid Id, Guid UserId, Guid QuestId, SubmissionStatus Status,
    IReadOnlyList<Guid> MediaIds, string? Comment, DateTimeOffset SubmittedAt);

public sealed record ListEventSubmissionsQuery(Guid EventId, SubmissionStatus? Status, int? Limit);

public sealed class ListEventSubmissions(ISubmissionRepository submissions)
{
    /// <summary>Organizer dashboard: e.g. everything still waiting for review.</summary>
    public async Task<IReadOnlyList<SubmissionListItem>> ExecuteAsync(ListEventSubmissionsQuery input, CancellationToken ct = default)
    {
        var rows = await submissions.ListByEventAsync(input.EventId, input.Status,
            Math.Min(input.Limit ?? 50, 200), ct);
        return rows.Select(s => new SubmissionListItem(
            s.Id, s.UserId, s.QuestId, s.Status, s.MediaIds, s.Comment, s.SubmittedAt)).ToList();
    }
}

public sealed record SubmitDeliverableCommand(Guid UserId, Guid QuestId, IReadOnlyCollection<Guid> MediaIds,
    string? Comment, DateTimeOffset? Now = null);

public sealed class SubmitDeliverable(
    IQuestRepository quests,
    ISubmissionRepository submissions,
    IMediaChecker media)
{
    public async Task<Guid> ExecuteAsync(SubmitDeliverableCommand input, CancellationToken ct = default)
    {
        var quest = await quests.FindByIdAsync(input.QuestId, ct) ?? throw new QuestNotFoundError(input.QuestId);

        var existing = await submissions.FindActiveByUserAndQuestAsync(input.UserId, input.QuestId, ct);
        if (existing is not null) throw new AlreadySubmittedError();

        var mediaIds = input.MediaIds.Distinct().ToList();
        var invalid = await media.FindInvalidAsync(input.UserId, mediaIds, ct);
        if (invalid.Count > 0) throw new InvalidMediaError(invalid);

        var submission = Submission.Submit(Guid.NewGuid(), input.UserId, quest, mediaIds,
            input.Comment, input.Now ?? DateTimeOffset.UtcNow);
        await submissions.SaveAsync(submission, ct);
        return submission.Id;
    }
}

public sealed record ReviewSubmissionCommand(Guid SubmissionId, Guid ReviewerId, bool Approved,
    string? Reason, DateTimeOffset? Now = null);

public sealed class ReviewSubmission(
    IQuestRepository quests,
    ISubmissionRepository submissions,
    IEventPublisher events)
{
    public async Task ExecuteAsync(ReviewSubmissionCommand input, CancellationToken ct = default)
    {
        var now = input.Now ?? DateTimeOffset.UtcNow;
        var submission = await submissions.FindByIdAsync(input.SubmissionId, ct)
            ?? throw new SubmissionNotFoundError(input.SubmissionId);

        if (input.Approved)
        {
            var quest = await quests.FindByIdAsync(submission.QuestId, ct)
                ?? throw new QuestNotFoundError(submission.QuestId);
            submission.Approve(input.ReviewerId, quest.XpReward, now);
        }
        else
        {
            submission.Reject(input.ReviewerId, input.Reason ?? "No reason given", now);
        }

        await submissions.SaveAsync(submission, ct);
        await events.PublishAsync(submission.PullEvents(), ct);
    }
}

public sealed record FindQuestsDueSoonQuery(DateTimeOffset From, DateTimeOffset To);

public sealed class FindQuestsDueSoon(IQuestRepository quests, IEventChecker events)
{
    /// <summary>Quests of PUBLISHED events whose deadline is in (from, to].</summary>
    public async Task<IReadOnlyList<DueQuest>> ExecuteAsync(FindQuestsDueSoonQuery input, CancellationToken ct = default)
    {
        var due = await quests.ListWithDeadlineBetweenAsync(input.From, input.To, ct);
        var published = await events.PublishedAmongAsync(due.Select(q => q.EventId).Distinct().ToList(), ct);
        return due
            .Where(q => q.Deadline is not null && published.Contains(q.EventId))
            .Select(q => new DueQuest(q.Id, q.EventId, q.Title, q.Deadline!.Value))
            .ToList();
    }
}

public sealed class FindActiveSubmitters(ISubmissionRepository submissions)
{
    /// <summary>Who already handed in (or got validated) for this quest.</summary>
    public Task<IReadOnlyList<Guid>> ExecuteAsync(Guid questId, CancellationToken ct = default) =>
        submissions.UserIdsWithActiveSubmissionAsync(questId, ct);
}
