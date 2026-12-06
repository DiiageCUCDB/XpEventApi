using DevFest.Domain.Enums;

namespace DevFest.Infrastructure.Entities;

public class Submission
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid QuestId { get; set; }
    public Guid EventId { get; set; }
    public SubmissionStatus Status { get; set; }
    public List<Guid> MediaIds { get; set; } = [];
    public string? Comment { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
}
