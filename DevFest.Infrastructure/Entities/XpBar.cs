namespace DevFest.Infrastructure.Entities;

public class XpBar
{
    public Guid EventId { get; set; }
    public string Title { get; set; } = null!;
    public int Target { get; set; }
}
