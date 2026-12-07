using System.Data.Common;
using System.Text.Json;
using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Application.Abstractions.Realtime;
using ErpAuthorization.Domain.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ErpAuthorization.Infrastructure.Outbox;

/// <summary>
/// Reliable outbox processor (at-least-once delivery). Handles three event types:
/// <code>
///   UserPermissionInvalidation -> drop the cached permissions, push "permissionsChanged"
///   ForceLogout                -> push "forceLogout"
///   EntityChanged              -> push "entityChanged" to the authorization admins
/// </code>
/// Safe with several API servers: rows are CLAIMED with a lease (UPDLOCK, READPAST), so each event is normally
/// handled by one server; a crashed server's lease expires and another server retries. Failures are retried
/// with exponential back-off and, after Outbox:MaxRetries attempts, parked as dead letters (FailedAt) instead
/// of being retried forever.
/// </summary>
internal sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    OutboxSignal signal,
    IOptions<OutboxOptions> options,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    private const int BatchSize = 50;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly OutboxOptions _options = options.Value;
    private DateTime _nextCleanupUtc = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var claimedCount = 0;

            try
            {
                claimedCount = await ProcessBatchAsync(stoppingToken);
                await CleanupIfDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox worker iteration failed");
            }

            // A full batch means more rows are probably waiting: keep draining without a pause.
            if (claimedCount >= BatchSize)
            {
                continue;
            }

            // Woken instantly by OutboxSignal, otherwise polls every few seconds.
            await signal.WaitAsync(PollInterval, stoppingToken);
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();

        var store = scope.ServiceProvider.GetRequiredService<OutboxStore>();
        var permissionCache = scope.ServiceProvider.GetRequiredService<IUserPermissionCache>();
        var notifier = scope.ServiceProvider.GetRequiredService<IAuthorizationNotifier>();

        await using var connection = await store.OpenAsync(stoppingToken);

        var events = await store.ClaimBatchAsync(connection, BatchSize, _options.LeaseSeconds, stoppingToken);

        var invalidations = events
            .Where(IsUserInvalidation)
            .GroupBy(outboxEvent => outboxEvent.UserId!.Value);

        // Many invalidations for the same user collapse into ONE cache removal + ONE push.
        foreach (var eventsOfUser in invalidations)
        {
            await DispatchInvalidationsAsync(store, connection, permissionCache, notifier, eventsOfUser, stoppingToken);
        }

        foreach (var outboxEvent in events.Where(outboxEvent => !IsUserInvalidation(outboxEvent)))
        {
            await DispatchSingleAsync(store, connection, notifier, outboxEvent, stoppingToken);
        }

        return events.Count;
    }

    private async Task DispatchInvalidationsAsync(
        OutboxStore store,
        DbConnection connection,
        IUserPermissionCache permissionCache,
        IAuthorizationNotifier notifier,
        IGrouping<Guid, OutboxEvent> eventsOfUser,
        CancellationToken stoppingToken)
    {
        var userId = eventsOfUser.Key;

        try
        {
            // The cache must be cleared FIRST: the client re-reads /api/auth/me right after the push.
            await permissionCache.RemoveAsync(userId, stoppingToken);

            var reason = eventsOfUser.Last().Payload ?? "Permissions changed";
            await notifier.UserPermissionsChangedAsync(userId, reason, stoppingToken);

            foreach (var outboxEvent in eventsOfUser)
            {
                await store.CompleteAsync(connection, outboxEvent.Id, stoppingToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            foreach (var outboxEvent in eventsOfUser)
            {
                await RecordFailureAsync(store, connection, outboxEvent, exception, stoppingToken);
            }
        }
    }

    private async Task DispatchSingleAsync(
        OutboxStore store,
        DbConnection connection,
        IAuthorizationNotifier notifier,
        OutboxEvent outboxEvent,
        CancellationToken stoppingToken)
    {
        try
        {
            switch (outboxEvent.EventType)
            {
                case OutboxEventTypes.ForceLogout when outboxEvent.UserId.HasValue:
                    var reason = outboxEvent.Payload ?? ForceLogoutReasons.Disabled;
                    await notifier.ForceLogoutAsync(outboxEvent.UserId.Value, reason, stoppingToken);
                    break;

                case OutboxEventTypes.EntityChanged:
                    var change = ReadEntityChange(outboxEvent);
                    await notifier.EntityChangedAsync(change.Entity, change.Action, change.Id, stoppingToken);
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Unknown or malformed outbox event '{outboxEvent.EventType}'.");
            }

            await store.CompleteAsync(connection, outboxEvent.Id, stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await RecordFailureAsync(store, connection, outboxEvent, exception, stoppingToken);
        }
    }

    private async Task RecordFailureAsync(
        OutboxStore store,
        DbConnection connection,
        OutboxEvent outboxEvent,
        Exception exception,
        CancellationToken stoppingToken)
    {
        var outcome = await store.FailAsync(connection, outboxEvent, exception, _options.MaxRetries, stoppingToken);

        if (outcome.IsDeadLetter)
        {
            logger.LogCritical(
                exception,
                "Outbox event {Id} ({Type}) failed {Attempts} times and was parked as a dead letter",
                outboxEvent.Id,
                outboxEvent.EventType,
                outcome.Attempt);
        }
        else
        {
            logger.LogWarning(
                exception,
                "Outbox event {Id} ({Type}) failed (attempt {Attempt}); retry in {Delay}s",
                outboxEvent.Id,
                outboxEvent.EventType,
                outcome.Attempt,
                outcome.RetryDelaySeconds);
        }
    }

    /// <summary>Hourly housekeeping: the table would otherwise grow forever.</summary>
    private async Task CleanupIfDueAsync(CancellationToken stoppingToken)
    {
        if (DateTime.UtcNow < _nextCleanupUtc)
        {
            return;
        }

        _nextCleanupUtc = DateTime.UtcNow.Add(CleanupInterval);

        using var scope = scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<OutboxStore>();

        var processedBefore = DateTime.UtcNow.AddDays(-_options.RetentionDays);
        var failedBefore = DateTime.UtcNow.AddDays(-_options.FailedRetentionDays);

        var deleted = await store.DeleteOldEventsAsync(processedBefore, failedBefore, stoppingToken);

        if (deleted > 0)
        {
            logger.LogInformation("Outbox cleanup removed {Count} old rows", deleted);
        }
    }

    private static bool IsUserInvalidation(OutboxEvent outboxEvent) =>
        outboxEvent.EventType == OutboxEventTypes.UserPermissionInvalidation && outboxEvent.UserId.HasValue;

    private static EntityChangedPayload ReadEntityChange(OutboxEvent outboxEvent)
    {
        var payload = JsonSerializer.Deserialize<EntityChangedPayload>(outboxEvent.Payload ?? "{}", JsonOptions);

        return payload ?? throw new InvalidOperationException("Empty EntityChanged payload.");
    }

    private sealed record EntityChangedPayload(string Entity, string Action, Guid? Id);
}
