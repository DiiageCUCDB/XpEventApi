using DevFest.Domain.Dto;
using DevFest.Domain.Enums;

namespace DevFest.Application.Interfaces;

public interface IXpService
{
    /// <summary>Idempotent per (source type, source id): a duplicate only recomputes the total.</summary>
    Task<AwardXpResponse> AwardAsync(Guid eventId, Guid userId, int amount, string reason, XpSourceType sourceType,
        Guid sourceId, Guid? awardedBy = null, CancellationToken ct = default);

    Task<XpProgressResponse> GetProgressAsync(Guid eventId, Guid userId, CancellationToken ct = default);
    Task UpsertBarAsync(Guid eventId, string title, int target, CancellationToken ct = default);
    Task<IReadOnlyList<LeaderboardEntryResponse>> GetLeaderboardAsync(Guid eventId, int? limit, CancellationToken ct = default);
}
