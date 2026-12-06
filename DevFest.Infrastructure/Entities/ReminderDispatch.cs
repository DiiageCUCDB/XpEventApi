namespace DevFest.Infrastructure.Entities;

/// <summary>Row of the ReminderDispatch table created by the initial migration (claims now live in Redis).</summary>
public class ReminderDispatch
{
    public string Key { get; set; } = null!;
    public DateTimeOffset SentAt { get; set; }
}
