namespace DevFest.Domain.Exceptions;

public sealed class EventNotFoundError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Event {id} not found");

public sealed class InvalidEventError(string message)
    : DomainError(DomainErrorKind.Invalid, message);
