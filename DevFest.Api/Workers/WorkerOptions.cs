namespace DevFest.Api.Workers;

public sealed class WorkerOptions
{
    public const string SectionName = "Workers";

    public bool Enabled { get; set; } = true;
    public int ReminderIntervalSeconds { get; set; } = 60;
    public int ReminderStartupDelaySeconds { get; set; } = 10;
}
