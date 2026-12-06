namespace DevFest.Domain.Exceptions;

public sealed class NotificationNotFoundError()
    : DomainError(DomainErrorKind.NotFound, "Notification not found");

public sealed class InvalidScheduleError(string message)
    : DomainError(DomainErrorKind.Invalid, message);

public sealed class ScheduledAnnouncementNotFoundError()
    : DomainError(DomainErrorKind.NotFound, "Scheduled announcement not found");

public sealed class AnnouncementNotPendingError()
    : DomainError(DomainErrorKind.Conflict, "This announcement was already sent, skipped or cancelled");
