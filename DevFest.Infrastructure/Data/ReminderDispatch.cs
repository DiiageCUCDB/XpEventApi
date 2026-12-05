namespace DevFest.Infrastructure.Data;

/// <summary>Row of the ReminderDispatch table created by the initial migration.</summary>
public sealed class ReminderDispatch
{
    public string Key { get; set; } = null!;
    public DateTimeOffset SentAt { get; set; }
}
