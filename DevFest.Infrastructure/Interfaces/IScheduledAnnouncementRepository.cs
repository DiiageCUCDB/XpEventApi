using DevFest.Domain.Enums;
using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

public interface IScheduledAnnouncementRepository
{
    Task SaveAsync(ScheduledAnnouncement announcement, CancellationToken ct = default);
    Task<ScheduledAnnouncement?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledAnnouncement>> ListAsync(Guid? eventId, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduledAnnouncement>> FindDueAsync(DateTimeOffset now, int limit, CancellationToken ct = default);

    /// <summary>Atomically moves a PENDING announcement to <paramref name="status"/>; false if someone else got it.</summary>
    Task<bool> ClaimAsync(Guid id, ScheduledStatus status, DateTimeOffset now, CancellationToken ct = default);

    /// <summary>Gives a claimed (SENT) announcement back to PENDING after a failed dispatch.</summary>
    Task ReleaseAsync(Guid id, CancellationToken ct = default);
}
