namespace DevFest.Domain.Enums;

public enum DevicePlatform
{
    ANDROID,
    IOS,
    WEB,
}

public enum NotificationType
{
    XP_AWARDED,
    SUBMISSION_REJECTED,
    EVENT_PUBLISHED,
    ANNOUNCEMENT,
    DEADLINE_REMINDER,
}

public enum ScheduledStatus
{
    PENDING,
    SENT,
    SKIPPED,
    CANCELLED,
}
