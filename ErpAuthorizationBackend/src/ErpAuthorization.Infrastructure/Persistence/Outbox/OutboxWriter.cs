using System.Data.Common;
using System.Text.Json;
using Dapper;
using ErpAuthorization.Domain.Auditing;
using ErpAuthorization.Domain.Outbox;

namespace ErpAuthorization.Infrastructure.Persistence.Outbox;

/// <summary>
/// Writes outbox rows INSIDE the caller's SQL transaction, so the business change and its notification
/// commit (or roll back) together. The outbox worker delivers them afterwards, with retries, so nothing
/// is lost if the API crashes between the commit and the delivery.
/// </summary>
internal static class OutboxWriter
{
    private const string InsertSql = """
        INSERT dbo.OutboxEvents (EventType, UserId, Payload)
        VALUES (@EventType, @UserId, @Payload);
        """;

    /// <summary>Drop the user's cached permissions and tell the user's browser to reload them.</summary>
    public static Task EnqueuePermissionInvalidationAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid userId,
        string reason,
        CancellationToken cancellationToken)
    {
        var row = new
        {
            EventType = OutboxEventTypes.UserPermissionInvalidation,
            UserId = (Guid?)userId,
            Payload = reason,
        };

        return connection.ExecuteAsync(new CommandDefinition(InsertSql, row, transaction, cancellationToken: cancellationToken));
    }

    /// <summary>Signs the user out of every open tab (account disabled / deleted / password reset).</summary>
    public static Task EnqueueForceLogoutAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid userId,
        string reason,
        CancellationToken cancellationToken)
    {
        var row = new
        {
            EventType = OutboxEventTypes.ForceLogout,
            UserId = (Guid?)userId,
            Payload = reason,
        };

        return connection.ExecuteAsync(new CommandDefinition(InsertSql, row, transaction, cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Tells the admin screens which lists to reload.
    /// The affected lists are derived from the audit action that was just written.
    /// </summary>
    public static Task EnqueueEntityChangedAsync(
        DbConnection connection,
        DbTransaction transaction,
        string auditAction,
        Guid? entityId,
        CancellationToken cancellationToken)
    {
        var (verb, entities) = DescribeChange(auditAction);

        var rows = entities
            .Append("audit-logs")
            .Select(entity => new
            {
                EventType = OutboxEventTypes.EntityChanged,
                UserId = (Guid?)null,
                Payload = JsonSerializer.Serialize(new { entity, action = verb, id = entityId }),
            });

        // Dapper executes the statement once per row.
        return connection.ExecuteAsync(new CommandDefinition(InsertSql, rows, transaction, cancellationToken: cancellationToken));
    }

    private static (string Verb, string[] Entities) DescribeChange(string auditAction)
    {
        return auditAction switch
        {
            AuditActions.RoleCreated => ("created", ["roles"]),

            // User rows show the role name, so the users list must reload too.
            AuditActions.RoleUpdated => ("updated", ["roles", "users"]),

            AuditActions.RoleGroupCreated => ("created", ["role-groups"]),
            AuditActions.RoleGroupUpdated => ("updated", ["role-groups", "users"]),

            AuditActions.UserCreated => ("created", ["users"]),
            AuditActions.UserDeleted => ("deleted", ["users"]),

            // Assignment, activation, password reset.
            _ => ("updated", ["users"]),
        };
    }
}
