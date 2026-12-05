using DevFest.Domain.Modules.Events;

namespace DevFest.Application.Modules.Events;

public interface IEventRepository
{
    Task<EventEntity?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<EventEntity>> FindAllAsync(bool publishedOnly, CancellationToken ct = default);
    Task SaveAsync(EventEntity @event, CancellationToken ct = default);
}
