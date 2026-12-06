using DevFest.Firebase.Models;

namespace DevFest.Firebase.Interfaces;

public interface IPushSender
{
    /// <summary>Returns the tokens the provider reported as invalid (safe to forget).</summary>
    Task<IReadOnlyList<string>> SendToTokensAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct = default);
    Task SendToTopicAsync(string topic, PushMessage message, CancellationToken ct = default);
    Task SubscribeToTopicAsync(IReadOnlyList<string> tokens, string topic, CancellationToken ct = default);
}
