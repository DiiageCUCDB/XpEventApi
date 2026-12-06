using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

public interface INotificationRepository
{
    Task SaveAsync(UserNotification notification, CancellationToken ct = default);
    Task<IReadOnlyList<UserNotification>> ListForUserAsync(Guid userId, bool unreadOnly, int limit, CancellationToken ct = default);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken ct = default);
    Task<bool> MarkReadAsync(Guid userId, Guid id, DateTimeOffset now, CancellationToken ct = default);
    Task MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken ct = default);
}
