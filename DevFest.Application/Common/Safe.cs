using Microsoft.Extensions.Logging;

namespace DevFest.Application.Common;

internal static class Safe
{
    /// <summary>Runs a side effect (XP bar, notification…) whose failure must not fail the main operation.</summary>
    public static async Task RunAsync(ILogger logger, string action, string id, Func<Task> run)
    {
        try
        {
            await run();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not {Action} for {Id}", action, id);
        }
    }
}
