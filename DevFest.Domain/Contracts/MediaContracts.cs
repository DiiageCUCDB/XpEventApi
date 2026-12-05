using System.ComponentModel.DataAnnotations;
using DatabaseExtensions.Application.Modules.Media;

namespace DatabaseExtensions.Api.Contracts;

public sealed record RequestUploadRequest(
    [Required, MaxLength(200)] string Filename,
    [Required, MaxLength(100)] string ContentType,
    [Range(1, long.MaxValue)] long SizeBytes);

public sealed record UploadTicketResponse(
    string Url,
    string Method,
    IReadOnlyDictionary<string, string> Headers,
    DateTimeOffset ExpiresAt)
{
    public static UploadTicketResponse From(SignedUpload upload) =>
        new(upload.Url, upload.Method, upload.Headers, upload.ExpiresAt);
}

public sealed record RequestUploadResponse(Guid MediaId, UploadTicketResponse Upload)
{
    public static RequestUploadResponse From(RequestUploadResult result) =>
        new(result.MediaId, UploadTicketResponse.From(result.Upload));
}

public sealed record DownloadUrlResponse(string Url);
