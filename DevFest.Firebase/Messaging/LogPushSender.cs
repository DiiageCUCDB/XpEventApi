using DatabaseExtensions.Application.Modules.Notifications;
using Microsoft.Extensions.Logging;

namespace DatabaseExtensions.Infrastructure.Messaging;

/// <summary>
/// Provider boundary. Logs jobs instead of calling FCM; swap this class for a Firebase adapter to go
/// production without changing any use case.
/// </summary>
public sealed class LogPushSender(ILogger<LogPushSender> logger) : IPushSender
{
    public Task<IReadOnlyList<string>> SendToTokensAsync(IReadOnlyList<string> tokens, PushMessage message,
        CancellationToken ct = default)
    {
        logger.LogInformation("PUSH → {Count} device(s): {Title} — {Body} | {Data}",
            tokens.Count, message.Title, message.Body,
            string.Join(", ", message.Data.Select(kv => $"{kv.Key}={kv.Value}")));
        return Task.FromResult<IReadOnlyList<string>>([]);
    }

    public Task SendToTopicAsync(string topic, PushMessage message, CancellationToken ct = default)
    {
        logger.LogInformation("PUSH → topic {Topic}: {Title} — {Body}", topic, message.Title, message.Body);
        return Task.CompletedTask;
    }

    public Task SubscribeToTopicAsync(IReadOnlyList<string> tokens, string topic, CancellationToken ct = default)
    {
        logger.LogInformation("SUBSCRIBE {Count} device(s) → {Topic}", tokens.Count, topic);
        return Task.CompletedTask;
    }
}
