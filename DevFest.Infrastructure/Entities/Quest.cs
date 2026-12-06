namespace DevFest.Infrastructure.Entities;

public class Quest
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string Title { get; set; } = null!;
    public int XpReward { get; set; }
    public DateTimeOffset? Deadline { get; set; }
    public bool RequiresMedia { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
