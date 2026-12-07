using System.Data.Common;
using Dapper;
using ErpAuthorization.Infrastructure.Persistence;

namespace ErpAuthorization.Infrastructure.Outbox;

/// <summary>A claimed row of dbo.OutboxEvents.</summary>
internal sealed record OutboxEvent(long Id, string EventType, Guid? UserId, string? Payload, int RetryCount);

/// <summary>
/// SQL for the outbox worker: claim, complete, fail and clean up events.
/// </summary>
internal sealed class OutboxStore(ISqlConnectionFactory connectionFactory)
{
    private const int CleanupBatchSize = 1000;
    private const int MaxErrorLength = 900;
    private const int MaxBackoffSeconds = 300;

    public Task<DbConnection> OpenAsync(CancellationToken cancellationToken) =>
        connectionFactory.OpenAsync(cancellationToken);

    /// <summary>
    /// Atomically claims a batch of due events with a lease.
    /// Other servers skip locked rows (READPAST) and never see rows whose lease is still valid.
    /// </summary>
    public async Task<IReadOnlyList<OutboxEvent>> ClaimBatchAsync(
        DbConnection connection,
        int batchSize,
        int leaseSeconds,
        CancellationToken cancellationToken)
    {
        const string sql = """
            ;WITH next AS (
                SELECT TOP (@batchSize) Id, EventType, UserId, Payload, RetryCount, LockedUntil
                FROM dbo.OutboxEvents WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE ProcessedAt IS NULL
                  AND FailedAt IS NULL
                  AND (NextAttemptAt IS NULL OR NextAttemptAt <= SYSUTCDATETIME())
                  AND (LockedUntil IS NULL OR LockedUntil < SYSUTCDATETIME())
                ORDER BY Id
            )
            UPDATE next
            SET LockedUntil = DATEADD(SECOND, @leaseSeconds, SYSUTCDATETIME())
            OUTPUT inserted.Id, inserted.EventType, inserted.UserId, inserted.Payload, inserted.RetryCount;
            """;

        var events = await connection.QueryAsync<OutboxEvent>(new CommandDefinition(
            sql,
            new { batchSize, leaseSeconds },
            cancellationToken: cancellationToken));

        // OUTPUT does not guarantee order.
        return events.OrderBy(outboxEvent => outboxEvent.Id).ToList();
    }

    public Task CompleteAsync(DbConnection connection, long eventId, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.OutboxEvents
            SET ProcessedAt = SYSUTCDATETIME(),
                LockedUntil = NULL,
                LastError = NULL
            WHERE Id = @eventId;
            """;

        return connection.ExecuteAsync(new CommandDefinition(sql, new { eventId }, cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Records a failed attempt with exponential back-off (2, 4, 8 ... seconds, at most 5 minutes).
    /// </summary>
    /// <returns>The attempt number, the retry delay and whether the event is now a dead letter.</returns>
    public async Task<FailureOutcome> FailAsync(
        DbConnection connection,
        OutboxEvent outboxEvent,
        Exception exception,
        int maxRetries,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.OutboxEvents
            SET RetryCount = @attempt,
                LastError = @error,
                LockedUntil = NULL,
                NextAttemptAt = DATEADD(SECOND, @delaySeconds, SYSUTCDATETIME()),
                FailedAt = CASE WHEN @isDeadLetter = 1 THEN SYSUTCDATETIME() ELSE NULL END
            WHERE Id = @Id;
            """;

        var attempt = outboxEvent.RetryCount + 1;
        var isDeadLetter = attempt >= maxRetries;
        var delaySeconds = (int)Math.Min(Math.Pow(2, attempt), MaxBackoffSeconds);

        var error = exception.Message.Length > MaxErrorLength
            ? exception.Message[..MaxErrorLength]
            : exception.Message;

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { outboxEvent.Id, attempt, error, delaySeconds, isDeadLetter },
            cancellationToken: cancellationToken));

        return new FailureOutcome(attempt, delaySeconds, isDeadLetter);
    }

    /// <summary>Deletes old processed and dead-letter events in small batches.</summary>
    /// <returns>The number of deleted rows.</returns>
    public async Task<int> DeleteOldEventsAsync(
        DateTime processedBefore,
        DateTime failedBefore,
        CancellationToken cancellationToken)
    {
        const string sql = """
            DELETE TOP (@batchSize)
            FROM dbo.OutboxEvents
            WHERE (ProcessedAt IS NOT NULL AND ProcessedAt < @processedBefore)
               OR (FailedAt IS NOT NULL AND FailedAt < @failedBefore);
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var totalDeleted = 0;
        int deleted;

        do
        {
            deleted = await connection.ExecuteAsync(new CommandDefinition(
                sql,
                new { batchSize = CleanupBatchSize, processedBefore, failedBefore },
                cancellationToken: cancellationToken));

            totalDeleted += deleted;
        }
        while (deleted == CleanupBatchSize && !cancellationToken.IsCancellationRequested);

        return totalDeleted;
    }

    internal readonly record struct FailureOutcome(int Attempt, int RetryDelaySeconds, bool IsDeadLetter);
}
