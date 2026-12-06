using System.ComponentModel.DataAnnotations;

namespace DevFest.Domain.Dto;

public sealed record RequestUploadRequest(
    [Required, MaxLength(200)] string Filename,
    [Required, MaxLength(100)] string ContentType,
    [Range(1, long.MaxValue)] long SizeBytes);

public sealed record UploadTicketResponse(
    string Url,
    string Method,
    IReadOnlyDictionary<string, string> Headers,
    DateTimeOffset ExpiresAt);

public sealed record RequestUploadResponse(Guid MediaId, UploadTicketResponse Upload);

public sealed record DownloadUrlResponse(string Url);
