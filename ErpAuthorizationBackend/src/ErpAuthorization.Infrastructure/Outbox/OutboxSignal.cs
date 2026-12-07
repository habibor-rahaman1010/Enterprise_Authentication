using System.Threading.Channels;
using ErpAuthorization.Application.Abstractions.Realtime;

namespace ErpAuthorization.Infrastructure.Outbox;

/// <summary>
/// Wakes the outbox worker immediately after a change commits, so users see the change in milliseconds
/// instead of waiting for the poll interval.
/// </summary>
/// <remarks>Singleton. Many signals in a row collapse into one wake-up (bounded channel of size 1).</remarks>
internal sealed class OutboxSignal : IOutboxSignal
{
    private readonly Channel<byte> _channel = Channel.CreateBounded<byte>(
        new BoundedChannelOptions(capacity: 1)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
        });

    public void Notify()
    {
        _channel.Writer.TryWrite(0);
    }

    /// <summary>Waits until <see cref="Notify"/> is called or <paramref name="maxWait"/> elapses.</summary>
    public async Task WaitAsync(TimeSpan maxWait, CancellationToken stoppingToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(maxWait);

        try
        {
            await _channel.Reader.ReadAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            // The poll interval elapsed without a signal - that is fine.
        }
    }
}
