using DevFest.Domain.Enums;
using DevFest.Infrastructure.Data;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DevFest.Infrastructure.Repositories;

public sealed class DeviceTokenRepository(AppDbContext db) : IDeviceTokenRepository
{
    public async Task UpsertAsync(DeviceToken device, CancellationToken ct = default)
    {
        var updated = await db.DeviceTokens
            .Where(d => d.Token == device.Token)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(d => d.UserId, device.UserId)
                .SetProperty(d => d.Platform, device.Platform)
                .SetProperty(d => d.UpdatedAt, device.UpdatedAt)
                .SetProperty(d => d.IsOrganizer, device.IsOrganizer), ct);

        if (updated == 0)
        {
            db.DeviceTokens.Add(device);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<IReadOnlyList<DeviceToken>> FindByUserAsync(Guid userId, CancellationToken ct = default) =>
        await db.DeviceTokens.Where(d => d.UserId == userId).ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> ListStudentUserIdsAsync(CancellationToken ct = default) =>
        await db.DeviceTokens
            .Where(d => !d.IsOrganizer)
            .Select(d => d.UserId)
            .Distinct()
            .ToListAsync(ct);

    public Task RemoveAsync(Guid userId, string token, CancellationToken ct = default) =>
        db.DeviceTokens.Where(d => d.UserId == userId && d.Token == token).ExecuteDeleteAsync(ct);

    public Task RemoveTokensAsync(IReadOnlyCollection<string> tokens, CancellationToken ct = default) =>
        db.DeviceTokens.Where(d => tokens.Contains(d.Token)).ExecuteDeleteAsync(ct);
}
