namespace DevFest.Domain.Exceptions;

public sealed class QuestNotFoundError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Quest {id} not found");

public sealed class InvalidQuestError(string message)
    : DomainError(DomainErrorKind.Invalid, message);

public sealed class SubmissionNotFoundError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Submission {id} not found");

public sealed class QuestClosedError()
    : DomainError(DomainErrorKind.Invalid, "The deadline for this quest has passed");

public sealed class MediaRequiredError()
    : DomainError(DomainErrorKind.Invalid, "This quest requires at least one file or video");

public sealed class AlreadySubmittedError()
    : DomainError(DomainErrorKind.Conflict, "You already have an active submission for this quest");

public sealed class InvalidTransitionError(string from, string to)
    : DomainError(DomainErrorKind.Conflict, $"Cannot go from {from} to {to}");

public sealed class InvalidMediaError(IEnumerable<Guid> ids)
    : DomainError(DomainErrorKind.Invalid,
        $"These files are unknown, not yours, or not confirmed: {string.Join(", ", ids)}");
