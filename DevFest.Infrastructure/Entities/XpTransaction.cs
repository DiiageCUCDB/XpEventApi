using DevFest.Domain.Enums;

namespace DevFest.Infrastructure.Entities;

public class XpTransaction
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid EventId { get; set; }
    public int Amount { get; set; }
    public string Reason { get; set; } = null!;
    public XpSourceType SourceType { get; set; }
    public Guid SourceId { get; set; }
    public Guid? AwardedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
