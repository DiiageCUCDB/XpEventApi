using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task SaveAsync(User user, CancellationToken ct = default);
}
