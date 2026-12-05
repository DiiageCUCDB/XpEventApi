using DatabaseExtensions.Application.Modules.Quests;
using DatabaseExtensions.Domain.Modules.Quests;
using DatabaseExtensions.Infrastructure.Data;
using DevFest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DatabaseExtensions.Infrastructure.Modules.Quests;

public sealed class QuestRepository(AppDbContext db) : IQuestRepository
{
    public Task<Quest?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Quests.FirstOrDefaultAsync(q => q.Id == id, ct);

    public async Task<IReadOnlyList<Quest>> ListByEventAsync(Guid eventId, CancellationToken ct = default) =>
        await db.Quests.Where(q => q.EventId == eventId).OrderBy(q => q.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Quest>> ListWithDeadlineBetweenAsync(DateTimeOffset from, DateTimeOffset to,
        CancellationToken ct = default) =>
        await db.Quests
            .Where(q => q.Deadline != null && q.Deadline > from && q.Deadline <= to)
            .OrderBy(q => q.Deadline)
            .ToListAsync(ct);

    public async Task SaveAsync(Quest quest, CancellationToken ct = default)
    {
        db.AddIfDetached(quest);
        await db.SaveChangesAsync(ct);
    }
}

public sealed class SubmissionRepository(AppDbContext db) : ISubmissionRepository
{
    public Task<Submission?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Submissions.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<Submission?> FindActiveByUserAndQuestAsync(Guid userId, Guid questId, CancellationToken ct = default) =>
        db.Submissions
            .Where(s => s.UserId == userId && s.QuestId == questId &&
                        (s.Status == SubmissionStatus.SUBMITTED || s.Status == SubmissionStatus.VALIDATED))
            .OrderByDescending(s => s.SubmittedAt)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Submission>> ListByUserAndEventAsync(Guid userId, Guid eventId,
        CancellationToken ct = default) =>
        await db.Submissions
            .Where(s => s.UserId == userId && s.EventId == eventId)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Submission>> ListByEventAsync(Guid eventId, SubmissionStatus? status, int limit,
        CancellationToken ct = default)
    {
        var query = db.Submissions.Where(s => s.EventId == eventId);
        if (status is { } wanted) query = query.Where(s => s.Status == wanted);

        return await query.OrderByDescending(s => s.SubmittedAt).Take(limit).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> UserIdsWithActiveSubmissionAsync(Guid questId,
        CancellationToken ct = default) =>
        await db.Submissions
            .Where(s => s.QuestId == questId &&
                        (s.Status == SubmissionStatus.SUBMITTED || s.Status == SubmissionStatus.VALIDATED))
            .Select(s => s.UserId)
            .Distinct()
            .ToListAsync(ct);

    public async Task SaveAsync(Submission submission, CancellationToken ct = default)
    {
        db.AddIfDetached(submission);
        await db.SaveChangesAsync(ct);
    }
}
