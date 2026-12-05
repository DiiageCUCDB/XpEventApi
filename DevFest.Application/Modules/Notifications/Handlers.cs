using DatabaseExtensions.Application.Common;
using DatabaseExtensions.Application.Modules.Xp;
using DatabaseExtensions.Domain.Modules.Events;
using DatabaseExtensions.Domain.Modules.Notifications;
using DatabaseExtensions.Domain.Modules.Quests;
using DatabaseExtensions.Domain.Modules.Xp;
using Microsoft.Extensions.Logging;

namespace DatabaseExtensions.Application.Modules.Notifications;

/// <summary>Domain-event side effects that turn business happenings into in-app + push notifications.</summary>
public sealed class XpAwardedNotificationHandler(NotifyUser notify, ILogger<XpAwardedNotificationHandler> logger)
    : DomainEventHandler<XpAwarded>
{
    public override Task HandleAsync(XpAwarded domainEvent, CancellationToken ct = default) =>
        HandlerSupport.TryAsync(logger, "notify XP", domainEvent.UserId.ToString(), () =>
            notify.ExecuteAsync(new NotifyUserCommand(domainEvent.UserId, NotificationType.XP_AWARDED,
                $"{(domainEvent.Amount > 0 ? "+" : "")}{domainEvent.Amount} XP",
                $"{domainEvent.Reason} · total : {domainEvent.NewTotal} XP",
                new Dictionary<string, string>
                {
                    ["eventId"] = domainEvent.EventId.ToString(),
                }, domainEvent.OccurredAt), ct));
}

public sealed class SubmissionRejectedNotificationHandler(NotifyUser notify,
    ILogger<SubmissionRejectedNotificationHandler> logger)
    : DomainEventHandler<SubmissionRejected>
{
    public override Task HandleAsync(SubmissionRejected domainEvent, CancellationToken ct = default) =>
        HandlerSupport.TryAsync(logger, "notify rejection", domainEvent.SubmissionId.ToString(), () =>
            notify.ExecuteAsync(new NotifyUserCommand(domainEvent.UserId, NotificationType.SUBMISSION_REJECTED,
                "Livrable à corriger",
                domainEvent.Reason,
                new Dictionary<string, string>
                {
                    ["eventId"] = domainEvent.EventId.ToString(),
                    ["questId"] = domainEvent.QuestId.ToString(),
                    ["submissionId"] = domainEvent.SubmissionId.ToString(),
                }, domainEvent.OccurredAt), ct));
}

public sealed class EventPublishedNotificationHandler(SendAnnouncement announce,
    ILogger<EventPublishedNotificationHandler> logger)
    : DomainEventHandler<EventPublished>
{
    public override Task HandleAsync(EventPublished domainEvent, CancellationToken ct = default) =>
        HandlerSupport.TryAsync(logger, "notify publication", domainEvent.EventId.ToString(), () =>
            announce.ExecuteAsync(new SendAnnouncementCommand(
                "Nouvel événement",
                domainEvent.Title,
                new Dictionary<string, string>
                {
                    ["eventId"] = domainEvent.EventId.ToString(),
                }), ct));
}
