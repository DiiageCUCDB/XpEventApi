using DevFest.Application.Common;
using DevFest.Application.Interfaces;
using DevFest.Application.Mappings;
using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using DevFest.Domain.Exceptions;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.Extensions.Logging;

namespace DevFest.Application.Services;

public sealed class QuestService(
    IQuestRepository quests,
    ISubmissionRepository submissions,
    IEventRepository events,
    IMediaRepository media,
    IXpService xp,
    INotificationService notifications,
    TimeProvider clock,
    ILogger<QuestService> logger) : IQuestService
{
    public async Task<QuestResponse> CreateAsync(Guid eventId, CreateQuestRequest request, CancellationToken ct = default)
    {
        if (await events.FindByIdAsync(eventId, ct) is null) throw new EventNotFoundError(eventId);
        if (string.IsNullOrWhiteSpace(request.Title)) throw new InvalidQuestError("Quest title is required");
        if (request.XpReward <= 0) throw new InvalidQuestError("Quest XP reward must be a positive integer");

        var quest = new Quest
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            Title = request.Title.Trim(),
            Description = request.Description,
            XpReward = request.XpReward,
            Deadline = request.Deadline,
            RequiresMedia = request.RequiresMedia ?? false,
            CreatedAt = clock.GetUtcNow(),
        };

        await quests.SaveAsync(quest, ct);
        return quest.ToResponse();
    }

    public async Task<IReadOnlyList<EventQuestResponse>> ListForEventAsync(Guid eventId, Guid userId,
        CancellationToken ct = default)
    {
        // Sequential on purpose: both repositories share the request-scoped DbContext.
        var questList = await quests.ListByEventAsync(eventId, ct);
        var mine = await submissions.ListByUserAndEventAsync(userId, eventId, ct);

        // Newest first: the first submission seen for a quest is the latest one.
        var latest = new Dictionary<Guid, Submission>();
        foreach (var s in mine) latest.TryAdd(s.QuestId, s);

        return questList.Select(q =>
        {
            var s = latest.GetValueOrDefault(q.Id);
            return new EventQuestResponse(q.Id, q.Title, q.Description, q.XpReward, q.Deadline, q.RequiresMedia,
                s is null ? null : new QuestSubmissionSummaryResponse(s.Id, s.Status.ToString(), s.RejectionReason));
        }).ToList();
    }

    public async Task<IReadOnlyList<SubmissionResponse>> ListSubmissionsAsync(Guid eventId, SubmissionStatus? status,
        int? limit, CancellationToken ct = default) =>
        (await submissions.ListByEventAsync(eventId, status, Math.Min(limit ?? 50, 200), ct))
        .Select(s => s.ToResponse()).ToList();

    public async Task<SubmitDeliverableResponse> SubmitAsync(Guid userId, Guid questId,
        SubmitDeliverableRequest request, CancellationToken ct = default)
    {
        var quest = await quests.FindByIdAsync(questId, ct) ?? throw new QuestNotFoundError(questId);

        if (await submissions.FindActiveByUserAndQuestAsync(userId, questId, ct) is not null)
            throw new AlreadySubmittedError();

        var mediaIds = request.MediaIds.Distinct().ToList();
        var invalid = await FindInvalidMediaAsync(userId, mediaIds, ct);
        if (invalid.Count > 0) throw new InvalidMediaError(invalid);

        var now = clock.GetUtcNow();
        if (quest.Deadline is not null && now > quest.Deadline) throw new QuestClosedError();
        if (quest.RequiresMedia && mediaIds.Count == 0) throw new MediaRequiredError();

        var submission = new Submission
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            QuestId = quest.Id,
            EventId = quest.EventId,
            Status = SubmissionStatus.SUBMITTED,
            MediaIds = mediaIds,
            Comment = request.Comment,
            SubmittedAt = now,
        };

        await submissions.SaveAsync(submission, ct);
        return new SubmitDeliverableResponse(submission.Id);
    }

    public async Task ReviewAsync(Guid submissionId, Guid reviewerId, ReviewSubmissionRequest request,
        CancellationToken ct = default)
    {
        var submission = await submissions.FindByIdAsync(submissionId, ct)
            ?? throw new SubmissionNotFoundError(submissionId);

        var target = request.Approved ? SubmissionStatus.VALIDATED : SubmissionStatus.REJECTED;
        if (submission.Status != SubmissionStatus.SUBMITTED)
            throw new InvalidTransitionError(submission.Status.ToString(), target.ToString());

        var quest = request.Approved
            ? await quests.FindByIdAsync(submission.QuestId, ct) ?? throw new QuestNotFoundError(submission.QuestId)
            : null;

        submission.Status = target;
        submission.ReviewedBy = reviewerId;
        submission.ReviewedAt = clock.GetUtcNow();
        if (!request.Approved) submission.RejectionReason = request.Reason ?? "No reason given";

        await submissions.SaveAsync(submission, ct);

        if (request.Approved)
        {
            await Safe.RunAsync(logger, "award quest XP", submission.Id.ToString(), () =>
                xp.AwardAsync(submission.EventId, submission.UserId, quest!.XpReward, "Quest validated",
                    XpSourceType.SUBMISSION, submission.Id, ct: ct));
        }
        else
        {
            await Safe.RunAsync(logger, "notify rejection", submission.Id.ToString(), () =>
                notifications.NotifyUserAsync(submission.UserId, NotificationType.SUBMISSION_REJECTED,
                    "Livrable à corriger", submission.RejectionReason!,
                    new Dictionary<string, string>
                    {
                        ["eventId"] = submission.EventId.ToString(),
                        ["questId"] = submission.QuestId.ToString(),
                        ["submissionId"] = submission.Id.ToString(),
                    }, ct));
        }
    }

    /// <summary>Ids that are unknown, not owned by <paramref name="ownerId"/>, or not yet confirmed.</summary>
    private async Task<IReadOnlyList<Guid>> FindInvalidMediaAsync(Guid ownerId, IReadOnlyCollection<Guid> mediaIds,
        CancellationToken ct)
    {
        if (mediaIds.Count == 0) return [];
        var found = (await media.FindManyByIdsAsync(mediaIds, ct)).ToDictionary(m => m.Id);
        return mediaIds.Where(id =>
            !found.TryGetValue(id, out var file) || file.OwnerId != ownerId || file.Status != MediaStatus.READY).ToList();
    }
}
