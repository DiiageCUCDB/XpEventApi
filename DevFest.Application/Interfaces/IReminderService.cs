namespace DevFest.Application.Interfaces;

public interface IReminderService
{
    /// <summary>Sends PENDING announcements whose time has come; skips ones that are too late.</summary>
    Task<int> DispatchDueAnnouncementsAsync(CancellationToken ct = default);

    /// <summary>One reminder per (quest, user, threshold) to students who have not handed in yet.</summary>
    Task<int> SendDeadlineRemindersAsync(CancellationToken ct = default);

    /// <summary>One scheduler pass. A failure is logged and never thrown, so the loop keeps running.</summary>
    Task RunTickAsync(CancellationToken ct = default);
}
