namespace DevFest.Domain.Exceptions;

public sealed class EmailAlreadyUsedError()
    : DomainError(DomainErrorKind.Conflict, "An account with this email already exists");

public sealed class InvalidCredentialsError()
    : DomainError(DomainErrorKind.Unauthorized, "Invalid email or password");

public sealed class InvalidRefreshTokenError()
    : DomainError(DomainErrorKind.Unauthorized, "Session expired, please sign in again");

public sealed class UserNotFoundError()
    : DomainError(DomainErrorKind.NotFound, "User not found");
