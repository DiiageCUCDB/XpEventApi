using DatabaseExtensions.Domain.Common;

namespace DatabaseExtensions.Domain.Modules.Identity;

public enum Role
{
    STUDENT,
    ORGANIZER,
}

public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public List<Role> Roles { get; private set; } = [];
    public DateTimeOffset CreatedAt { get; private set; }

    private User() { }

    public static User Register(Guid id, string email, string passwordHash, string displayName, DateTimeOffset now) =>
        new()
        {
            Id = id,
            Email = NormalizeEmail(email),
            PasswordHash = passwordHash,
            DisplayName = displayName.Trim(),
            Roles = [Role.STUDENT],
            CreatedAt = now,
        };

    public static User CreateOrganizer(Guid id, string email, string passwordHash, string displayName, DateTimeOffset now) =>
        new()
        {
            Id = id,
            Email = NormalizeEmail(email),
            PasswordHash = passwordHash,
            DisplayName = displayName.Trim(),
            Roles = [Role.ORGANIZER],
            CreatedAt = now,
        };

    public static User Reconstitute(Guid id, string email, string passwordHash, string displayName, List<Role> roles, DateTimeOffset createdAt) =>
        new()
        {
            Id = id,
            Email = email,
            PasswordHash = passwordHash,
            DisplayName = displayName,
            Roles = [.. roles],
            CreatedAt = createdAt,
        };

    public void UpdatePassword(string passwordHash) => PasswordHash = passwordHash;
    public void UpdateDisplayName(string displayName) => DisplayName = displayName.Trim();
    public void PromoteToOrganizer()
    {
        if (!Roles.Contains(Role.ORGANIZER)) Roles.Add(Role.ORGANIZER);
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}

public sealed class EmailAlreadyUsedError() : DomainError(DomainErrorKind.Conflict, "An account with this email already exists");

public sealed class InvalidCredentialsError() : DomainError(DomainErrorKind.Unauthorized, "Invalid email or password");

public sealed class InvalidRefreshTokenError() : DomainError(DomainErrorKind.Unauthorized, "Session expired, please sign in again");

public sealed class UserNotFoundError() : DomainError(DomainErrorKind.NotFound, "User not found");
