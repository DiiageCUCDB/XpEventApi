using DatabaseExtensions.Application.Modules.Identity;
using DatabaseExtensions.Domain.Modules.Identity;
using DatabaseExtensions.Infrastructure.Data;
using DevFest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DatabaseExtensions.Infrastructure.Modules.Identity;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> FindByEmailAsync(string email, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task SaveAsync(User user, CancellationToken ct = default)
    {
        db.AddIfDetached(user);
        await db.SaveChangesAsync(ct);
    }
}
