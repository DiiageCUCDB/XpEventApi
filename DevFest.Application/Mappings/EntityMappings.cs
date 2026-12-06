using DevFest.Domain.Dto;
using DevFest.Infrastructure.Entities;

namespace DevFest.Application.Mappings;

public static class EntityMappings
{
    public static EventResponse ToResponse(this Event e) => new(
        e.Id, e.Title, e.Description, e.Location, e.StartsAt, e.EndsAt, e.XpTarget,
        e.Status.ToString(), e.CreatedBy, e.CreatedAt);

    public static QuestResponse ToResponse(this Quest q) => new(
        q.Id, q.EventId, q.Title, q.Description, q.XpReward, q.Deadline, q.RequiresMedia, q.CreatedAt);

    public static SubmissionResponse ToResponse(this Submission s) => new(
        s.Id, s.UserId, s.QuestId, s.Status.ToString(), s.MediaIds, s.Comment, s.SubmittedAt);

    public static NotificationResponse ToResponse(this UserNotification n) => new(
        n.Id, n.UserId, n.Type.ToString(), n.Title, n.Body, n.Data, n.CreatedAt, n.ReadAt);

    public static ScheduledAnnouncementResponse ToResponse(this ScheduledAnnouncement a) => new(
        a.Id, a.EventId, a.Title, a.Body, a.SendAt, a.Status.ToString(), a.CreatedBy, a.CreatedAt, a.SentAt);
}
