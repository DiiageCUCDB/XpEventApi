using DevFest.Application.Common;
using DevFest.Application.Configuration;
using DevFest.Application.Interfaces;
using DevFest.Domain.Enums;
using DevFest.Infrastructure.Interfaces;
using DevFest.Redis.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DevFest.Application.Services;

public sealed class ReminderService(
    IScheduledAnnouncementRepository announcements,
    IQuestRepository quests,
    ISubmissionRepository submissions,
    IDeviceTokenRepository devices,
    IReminderLedger ledger,
    INotificationService notifications,
    IOptions<ReminderOptions> options,
    TimeProvider clock,
    ILogger<ReminderService> logger) : IReminderService
{
    public async Task<int> DispatchDueAnnouncementsAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var maxLateness = TimeSpan.FromMinutes(options.Value.MaxLatenessMinutes);
        var due = await announcements.FindDueAsync(now, 50, ct);
        var sent = 0;

        foreach (var announcement in due)
        {
            if (now - announcement.SendAt > maxLateness)
            {
                if (await announcements.ClaimAsync(announcement.Id, ScheduledStatus.SKIPPED, now, ct))
                    logger.LogWarning("Skipped stale announcement {Id}", announcement.Id);
                continue;
            }

            if (!await announcements.ClaimAsync(announcement.Id, ScheduledStatus.SENT, now, ct)) continue;

            try
            {
                var data = new Dictionary<string, string>();
                if (announcement.EventId is { } eventId) data["eventId"] = eventId.ToString();

                await notifications.SendAnnouncementAsync(announcement.Title, announcement.Body, data, ct);
                sent++;
            }
            catch (Exception ex)
            {
                await announcements.ReleaseAsync(announcement.Id, ct);
                logger.LogError(ex, "Failed to dispatch announcement {Id}", announcement.Id);
            }
        }

        return sent;
    }

    /// <summary>
    /// One reminder per (quest, user, threshold): the closest configured threshold
    /// (e.g. 24 h then 2 h) wins, so a quest never spams users.
    /// </summary>
    public async Task<int> SendDeadlineRemindersAsync(CancellationToken ct = default)
    {
        var offsets = options.Value.DeadlineOffsetsHours.Order().ToList();
        if (offsets.Count == 0) return 0;

        var now = clock.GetUtcNow();
        var due = await quests.ListDueAsync(now, now.AddHours(offsets[^1]), ct);
        var students = await devices.ListStudentUserIdsAsync(ct);
        var sent = 0;

        foreach (var quest in due)
        {
            if (quest.Deadline is not { } deadline) continue;

            var remainingHours = (deadline - now).TotalHours;
            if (remainingHours <= 0) continue;

            int? threshold = offsets.Cast<int?>().FirstOrDefault(o => o >= remainingHours);
            if (threshold is null) continue;

            var submitted = (await submissions.UserIdsWithActiveSubmissionAsync(quest.Id, ct)).ToHashSet();
            foreach (var userId in students.Where(id => !submitted.Contains(id)))
            {
                var key = $"deadline:{quest.Id}:{threshold}h:{userId}";
                if (!await ledger.ClaimAsync(key, now, ct)) continue;

                try
                {
                    await notifications.NotifyUserAsync(userId, NotificationType.DEADLINE_REMINDER,
                        "Deadline proche",
                        $"« {quest.Title} » est à rendre dans {RemainingTime.Format(deadline - now)}.",
                        new Dictionary<string, string>
                        {
                            ["eventId"] = quest.EventId.ToString(),
                            ["questId"] = quest.Id.ToString(),
                        }, ct);
                    sent++;
                }
                catch (Exception ex)
                {
                    await ledger.ReleaseAsync(key, ct);
                    logger.LogError(ex, "Reminder failed for quest {QuestId} / user {UserId}", quest.Id, userId);
                }
            }
        }

        return sent;
    }

    public async Task RunTickAsync(CancellationToken ct = default)
    {
        try
        {
            var dispatched = await DispatchDueAnnouncementsAsync(ct);
            var reminders = await SendDeadlineRemindersAsync(ct);
            if (dispatched > 0 || reminders > 0)
                logger.LogInformation("Reminder tick: {Announcements} announcements, {Reminders} reminders",
                    dispatched, reminders);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reminder tick failed");
        }
    }
}
