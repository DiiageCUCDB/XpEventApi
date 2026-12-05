using DatabaseExtensions.Application.Modules.Media;
using DatabaseExtensions.Domain.Modules.Media;
using DatabaseExtensions.Infrastructure.Data;
using DevFest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DatabaseExtensions.Infrastructure.Modules.Media;

public sealed class MediaRepository(AppDbContext db) : IMediaRepository
{
    public Task<MediaFile?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.MediaFiles.FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IReadOnlyList<MediaFile>> FindManyByIdsAsync(IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default)
    {
        if (ids.Count == 0) return [];
        return await db.MediaFiles.Where(m => ids.Contains(m.Id)).ToListAsync(ct);
    }

    public async Task SaveAsync(MediaFile file, CancellationToken ct = default)
    {
        db.AddIfDetached(file);
        await db.SaveChangesAsync(ct);
    }
}
