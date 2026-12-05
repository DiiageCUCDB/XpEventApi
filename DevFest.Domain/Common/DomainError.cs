namespace DatabaseExtensions.Domain.Common;

public enum DomainErrorKind
{
    NotFound,
    Conflict,
    Invalid,
    Forbidden,
    Unauthorized,
}

/// <summary>Base exception for expected business failures, translated to HTTP status codes by the API.</summary>
public class DomainError : Exception
{
    public DomainErrorKind Kind { get; }

    public DomainError(DomainErrorKind kind, string message) : base(message)
    {
        Kind = kind;
    }
}

public abstract record DomainEvent(string Name, DateTimeOffset OccurredAt);
