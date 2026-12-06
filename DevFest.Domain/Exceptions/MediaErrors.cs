namespace DevFest.Domain.Exceptions;

public sealed class MediaNotFoundError(Guid id)
    : DomainError(DomainErrorKind.NotFound, $"Media {id} not found");

public sealed class UnsupportedMediaTypeError(string type)
    : DomainError(DomainErrorKind.Invalid, $"File type {type} is not allowed");

public sealed class FileTooLargeError(long maxMb)
    : DomainError(DomainErrorKind.Invalid, $"File exceeds the {maxMb} MB limit for this type");

public sealed class UploadNotFoundError()
    : DomainError(DomainErrorKind.Invalid, "The file was not uploaded yet");

public sealed class UploadMismatchError()
    : DomainError(DomainErrorKind.Invalid, "Uploaded file size does not match what was declared");

public sealed class MediaNotReadyError()
    : DomainError(DomainErrorKind.Conflict, "Upload not confirmed yet");

public sealed class MediaForbiddenError()
    : DomainError(DomainErrorKind.Forbidden, "You cannot access this file");
