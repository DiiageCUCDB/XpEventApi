namespace DevFest.Domain.Exceptions;

public enum DomainErrorKind
{
    NotFound,
    Conflict,
    Invalid,
    Forbidden,
    Unauthorized,
}

/// <summary>Base exception for expected business failures, translated to HTTP status codes by the API.</summary>
public class DomainError(DomainErrorKind kind, string message) : Exception(message)
{
    public DomainErrorKind Kind { get; } = kind;
}
