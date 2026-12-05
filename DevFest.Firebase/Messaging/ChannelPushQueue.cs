using System.Threading.Channels;
using DatabaseExtensions.Application.Modules.Notifications;

namespace DevFest.Infrastructure.Messaging;

public sealed class ChannelPushQueue : IPushQueue
{
    private readonly Channel<PushJob> _queue = Channel.CreateUnbounded<PushJob>(new UnboundedChannelOptions
    {
        SingleReader = true,
        SingleWriter = false,
    });

    public Task EnqueueAsync(PushJob job, CancellationToken ct = default) =>
        _queue.Writer.WriteAsync(job, ct).AsTask();

    public ChannelReader<PushJob> Reader => _queue.Reader;
}
