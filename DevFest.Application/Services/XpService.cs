using DevFest.Application.Common;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using DevFest.Domain.Enums;
using DevFest.Domain.Exceptions;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.Extensions.Logging;

namespace DevFest.Application.Services;

public sealed class XpService(
    IXpRepository xp,
    INotificationService notifications,
    TimeProvider clock,
    ILogger<XpService> logger) : IXpService
{
    public async Task<AwardXpResponse> AwardAsync(Guid eventId, Guid userId, int amount, string reason,
        XpSourceType sourceType, Guid sourceId, Guid? awardedBy = null, CancellationToken ct = default)
    {
        if (amount == 0) throw new InvalidXpAmountError();

        var transaction = new XpTransaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EventId = eventId,
            Amount = amount,
            Reason = reason,
            SourceType = sourceType,
            SourceId = sourceId,
            AwardedBy = awardedBy,
            CreatedAt = clock.GetUtcNow(),
        };

        var appended = await xp.AppendAsync(transaction, ct);
        var total = await xp.TotalForUserAsync(eventId, userId, ct);

        if (appended)
        {
            await Safe.RunAsync(logger, "notify XP", userId.ToString(), () =>
                notifications.NotifyUserAsync(userId, NotificationType.XP_AWARDED,
                    $"{(amount > 0 ? "+" : "")}{amount} XP",
                    $"{reason} · total : {total} XP",
                    new Dictionary<string, string> { ["eventId"] = eventId.ToString() }, ct));
        }

        return new AwardXpResponse(appended, total);
    }

    public async Task<XpProgressResponse> GetProgressAsync(Guid eventId, Guid userId, CancellationToken ct = default)
    {
        var bar = await xp.FindBarAsync(eventId, ct) ?? throw new XpBarNotFoundError(eventId);
        var total = await xp.TotalForUserAsync(eventId, userId, ct);
        var percent = Math.Max(0, Math.Min(100, (int)Math.Round((double)total / bar.Target * 100)));
        return new XpProgressResponse(bar.EventId, bar.Title, total, bar.Target, percent, total >= bar.Target);
    }

    public async Task UpsertBarAsync(Guid eventId, string title, int target, CancellationToken ct = default)
    {
        if (target <= 0) throw new InvalidXpBarError();

        var bar = await xp.FindBarAsync(eventId, ct);
        if (bar is null) bar = new XpBar { EventId = eventId, Title = title, Target = target };
        else bar.Target = target;

        await xp.SaveBarAsync(bar, ct);
    }

    public async Task<IReadOnlyList<LeaderboardEntryResponse>> GetLeaderboardAsync(Guid eventId, int? limit,
        CancellationToken ct = default)
    {
        var rows = await xp.LeaderboardAsync(eventId, Math.Min(limit ?? 10, 100), ct);
        return rows.Select((row, index) => new LeaderboardEntryResponse(index + 1, row.UserId, row.Total)).ToList();
    }
}
