namespace ErpAuthorization.Application.Abstractions.Realtime;

/// <summary>
/// Wakes the outbox worker right after a change was committed, so notifications are delivered
/// in milliseconds instead of waiting for the next poll.
/// </summary>
/// <remarks>
/// The notifications themselves are outbox rows written in the SAME SQL transaction as the change.
/// This signal is only a "deliver now" hint; nothing is lost if it is never sent.
/// </remarks>
public interface IOutboxSignal
{
    void Notify();
}
