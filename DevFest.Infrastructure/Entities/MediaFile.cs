using DevFest.Domain.Enums;

namespace DevFest.Infrastructure.Entities;

public class MediaFile
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string ObjectKey { get; set; } = null!;
    public string OriginalName { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public MediaKind Kind { get; set; }
    public long SizeBytes { get; set; }
    public MediaStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
}
