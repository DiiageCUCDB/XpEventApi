using DevFest.Domain.Enums;
using DevFest.Domain.Exceptions;

namespace DevFest.Application.Common;

public static class MediaPolicy
{
    private const long Mb = 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, (MediaKind Kind, long MaxBytes)> Rules =
        new Dictionary<string, (MediaKind, long)>
        {
            ["video/mp4"] = (MediaKind.VIDEO, 500 * Mb),
            ["video/quicktime"] = (MediaKind.VIDEO, 500 * Mb),
            ["image/jpeg"] = (MediaKind.IMAGE, 20 * Mb),
            ["image/png"] = (MediaKind.IMAGE, 20 * Mb),
            ["application/pdf"] = (MediaKind.DOCUMENT, 20 * Mb),
        };

    public static MediaKind Check(string contentType, long sizeBytes)
    {
        if (!Rules.TryGetValue(contentType, out var rule)) throw new UnsupportedMediaTypeError(contentType);
        if (sizeBytes <= 0 || sizeBytes > rule.MaxBytes) throw new FileTooLargeError(rule.MaxBytes / Mb);
        return rule.Kind;
    }

    public static string SafeName(string name)
    {
        var chars = name.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-' ? c : '_').ToArray();
        var safe = new string(chars);
        return safe.Length <= 100 ? safe : safe[^100..];
    }
}
