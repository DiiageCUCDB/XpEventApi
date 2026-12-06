namespace DevFest.Application.Configuration;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public int RefreshTtlSeconds { get; set; } = 2_592_000;
}
