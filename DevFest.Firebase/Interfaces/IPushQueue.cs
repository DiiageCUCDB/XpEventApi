using System.Threading.Channels;
using DevFest.Firebase.Models;

namespace DevFest.Firebase.Interfaces;

/// <summary>Push jobs are queued so that an HTTP request never waits for the provider.</summary>
public interface IPushQueue
{
    Task EnqueueAsync(PushJob job, CancellationToken ct = default);

    ChannelReader<PushJob> Reader { get; }
}
