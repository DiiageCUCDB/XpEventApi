using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

public interface IEventRepository
{
    Task<Event?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Event>> FindAllAsync(bool publishedOnly, CancellationToken ct = default);
    Task SaveAsync(Event @event, CancellationToken ct = default);
}
