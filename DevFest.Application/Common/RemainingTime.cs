namespace DevFest.Application.Common;

public static class RemainingTime
{
    /// <summary>"3 h" / "45 min", for reminder texts.</summary>
    public static string Format(TimeSpan remaining)
    {
        var minutes = Math.Max(1, (int)Math.Round(remaining.TotalMinutes));
        if (minutes >= 120) return $"{Math.Round(minutes / 60.0, MidpointRounding.AwayFromZero)} h";
        return $"{minutes} min";
    }
}
