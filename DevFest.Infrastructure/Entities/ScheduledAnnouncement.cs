using DevFest.Domain.Enums;

namespace DevFest.Infrastructure.Entities;

public class ScheduledAnnouncement
{
    public Guid Id { get; set; }
    public Guid? EventId { get; set; }
    public string Title { get; set; } = null!;
    public string Body { get; set; } = null!;
    public DateTimeOffset SendAt { get; set; }
    public ScheduledStatus Status { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
}
