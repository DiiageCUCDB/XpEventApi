using DatabaseExtensions.Application.Modules.Events;
using DatabaseExtensions.Application.Modules.Media;
using DatabaseExtensions.Application.Modules.Quests;
using DatabaseExtensions.Domain.Modules.Media;

namespace DatabaseExtensions.Infrastructure.Modules.Quests;

public sealed class EventChecker(IEventRepository events) : IEventChecker
{
    public async Task<bool> ExistsAsync(Guid eventId, CancellationToken ct = default) =>
        await events.FindByIdAsync(eventId, ct) is not null;

    public async Task<IReadOnlySet<Guid>> PublishedAmongAsync(IReadOnlyCollection<Guid> eventIds,
        CancellationToken ct = default)
    {
        if (eventIds.Count == 0) return new HashSet<Guid>();
        var published = (await events.FindAllAsync(true, ct)).Select(e => e.Id).ToHashSet();
        return eventIds.Where(published.Contains).ToHashSet();
    }
}

public sealed class MediaChecker(IMediaRepository media) : IMediaChecker
{
    public async Task<IReadOnlyList<Guid>> FindInvalidAsync(Guid ownerId, IReadOnlyCollection<Guid> mediaIds,
        CancellationToken ct = default)
    {
        if (mediaIds.Count == 0) return [];
        var found = (await media.FindManyByIdsAsync(mediaIds, ct)).ToDictionary(m => m.Id);
        return mediaIds.Where(id =>
            !found.TryGetValue(id, out var file) || file.OwnerId != ownerId || file.Status != MediaStatus.READY).ToList();
    }
}
