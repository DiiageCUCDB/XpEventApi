namespace DevFest.Application.Configuration;

public sealed class ReminderOptions
{
    public const string SectionName = "Reminders";

    /// <summary>Hours before a quest deadline at which a reminder is sent. Empty disables reminders.</summary>
    public int[] DeadlineOffsetsHours { get; set; } = [];

    /// <summary>A scheduled announcement later than this is skipped instead of sent.</summary>
    public int MaxLatenessMinutes { get; set; } = 15;
}
