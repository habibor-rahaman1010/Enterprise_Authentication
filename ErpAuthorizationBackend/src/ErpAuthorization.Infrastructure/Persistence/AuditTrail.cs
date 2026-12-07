using System.Data.Common;
using Dapper;
using ErpAuthorization.Infrastructure.Persistence.Outbox;

namespace ErpAuthorization.Infrastructure.Persistence;

/// <summary>
/// Writes an audit entry and the matching "entity changed" notification inside the caller's transaction,
/// so a committed change can never be missing from the audit log.
/// </summary>
internal static class AuditTrail
{
    private const string InsertSql = """
        INSERT dbo.AuthorizationAuditLogs (ActorUserId, TargetUserId, Action, Details)
        VALUES (@ActorUserId, @TargetUserId, @Action, @Details);
        """;

    /// <param name="connection">Open connection.</param>
    /// <param name="transaction">The transaction of the business change.</param>
    /// <param name="actorUserId">Who made the change.</param>
    /// <param name="targetUserId">The user the change is about, if any.</param>
    /// <param name="action">One of <see cref="Domain.Auditing.AuditActions"/>.</param>
    /// <param name="details">Free text (a role id, a user name, ...).</param>
    /// <param name="entityId">Id sent with the realtime "entity changed" notification.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public static async Task WriteAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid? actorUserId,
        Guid? targetUserId,
        string action,
        string? details,
        Guid? entityId,
        CancellationToken cancellationToken)
    {
        var entry = new
        {
            ActorUserId = actorUserId,
            TargetUserId = targetUserId,
            Action = action,
            Details = details,
        };

        await connection.ExecuteAsync(new CommandDefinition(InsertSql, entry, transaction, cancellationToken: cancellationToken));

        await OutboxWriter.EnqueueEntityChangedAsync(connection, transaction, action, entityId, cancellationToken);
    }
}
