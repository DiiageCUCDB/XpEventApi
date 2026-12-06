namespace DevFest.Storage.Models;

public sealed record SignedUpload(string Url, string Method, Dictionary<string, string> Headers, DateTimeOffset ExpiresAt);

public sealed record StoredObject(long SizeBytes);

public sealed record LocalDownload(Stream Content, string FileName);
