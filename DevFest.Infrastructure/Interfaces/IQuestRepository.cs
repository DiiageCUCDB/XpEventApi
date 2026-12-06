using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

public interface IQuestRepository
{
    Task<Quest?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Quest>> ListByEventAsync(Guid eventId, CancellationToken ct = default);

    /// <summary>Quests of PUBLISHED events whose deadline is in (from, to].</summary>
    Task<IReadOnlyList<Quest>> ListDueAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default);
    Task SaveAsync(Quest quest, CancellationToken ct = default);
}
