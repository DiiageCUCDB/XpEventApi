using DevFest.Infrastructure.Entities;

namespace DevFest.Infrastructure.Interfaces;

public interface IMediaRepository
{
    Task<MediaFile?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<MediaFile>> FindManyByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task SaveAsync(MediaFile file, CancellationToken ct = default);
}
