using System.ComponentModel.DataAnnotations;
using DevFest.Application.Modules.Xp;

namespace DevFest.Api.Contracts;

public sealed record
    AwardXpRequest(
    [Required] Guid UserId,
    [Range(-100, 100)] int Amount,
    [Required, MaxLength(200)] string Reason);

public sealed record AwardXpResponse(bool Awarded, int Total);

public sealed record XpProgressResponse(
    Guid EventId,
    string Title,
    int Total,
    int Target,
    int Percent,
    bool Unlocked)
{
    public static XpProgressResponse From(XpProgressView view) => new(
        view.EventId, view.Title, view.Total, view.Target, view.Percent, view.Unlocked);
}

public sealed record LeaderboardEntryResponse(int Rank, Guid UserId, int Total)
{
    public static LeaderboardEntryResponse From(LeaderboardEntry entry) => new(entry.Rank, entry.UserId, entry.Total);
}
