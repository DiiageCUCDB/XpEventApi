namespace DevFest.Domain.Exceptions;

public sealed class InvalidXpAmountError()
    : DomainError(DomainErrorKind.Invalid, "XP amount must be a non-zero integer");

public sealed class XpBarNotFoundError(Guid eventId)
    : DomainError(DomainErrorKind.NotFound, $"No XP bar configured for event {eventId}");

public sealed class InvalidXpBarError()
    : DomainError(DomainErrorKind.Invalid, "XP bar target must be a positive integer");
