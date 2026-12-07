using System.Data.Common;
using Dapper;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Features.UserAssignments;
using ErpAuthorization.Domain.Auditing;
using ErpAuthorization.Infrastructure.Persistence.Outbox;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

internal sealed class UserAssignmentRepository(ISqlConnectionFactory connectionFactory) : IUserAssignmentRepository
{
    private const string ActiveRoleCountSql = "SELECT COUNT(1) FROM dbo.Roles WHERE Id = @Id AND IsActive = 1";
    private const string ActiveRoleGroupCountSql = "SELECT COUNT(1) FROM dbo.RoleGroups WHERE Id = @Id AND IsActive = 1";
    private const string UserCountSql = "SELECT COUNT(1) FROM dbo.Users WHERE Id = @Id";

    public async Task<UserAuthorizationAssignmentView?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                a.UserId,
                a.RoleId,
                r.RoleCode,
                r.RoleName,
                a.RoleGroupId,
                g.GroupCode,
                g.GroupName,
                a.AuthorizationVersion
            FROM dbo.UserAuthorizationAssignments a
            LEFT JOIN dbo.Roles r ON r.Id = a.RoleId
            LEFT JOIN dbo.RoleGroups g ON g.Id = a.RoleGroupId
            WHERE a.UserId = @userId
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<UserAuthorizationAssignmentView>(
            new CommandDefinition(sql, new { userId }, cancellationToken: cancellationToken));
    }

    public Task AssignAsync(
        Guid userId,
        Guid? roleId,
        Guid? roleGroupId,
        Guid? actorId,
        CancellationToken cancellationToken)
    {
        const string upsertSql = """
            MERGE dbo.UserAuthorizationAssignments AS target
            USING (SELECT @UserId AS UserId) AS source
                ON target.UserId = source.UserId
            WHEN MATCHED THEN
                UPDATE SET
                    RoleId = @RoleId,
                    RoleGroupId = @RoleGroupId,
                    AuthorizationVersion = target.AuthorizationVersion + 1,
                    AssignedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN
                INSERT (UserId, RoleId, RoleGroupId)
                VALUES (@UserId, @RoleId, @RoleGroupId);
            """;

        return connectionFactory.ExecuteInTransactionAsync(
            async (connection, transaction) =>
            {
                if (roleId is Guid requestedRoleId &&
                    !await ExistsAsync(connection, transaction, ActiveRoleCountSql, requestedRoleId, cancellationToken))
                {
                    throw new ValidationException("Active role not found.");
                }

                if (roleGroupId is Guid requestedGroupId &&
                    !await ExistsAsync(connection, transaction, ActiveRoleGroupCountSql, requestedGroupId, cancellationToken))
                {
                    throw new ValidationException("Active role group not found.");
                }

                if (!await ExistsAsync(connection, transaction, UserCountSql, userId, cancellationToken))
                {
                    throw new NotFoundException("User not found.");
                }

                await connection.ExecuteAsync(new CommandDefinition(
                    upsertSql,
                    new { UserId = userId, RoleId = roleId, RoleGroupId = roleGroupId },
                    transaction,
                    cancellationToken: cancellationToken));

                await BumpSecurityVersionAsync(connection, transaction, userId, cancellationToken);

                await OutboxWriter.EnqueuePermissionInvalidationAsync(
                    connection,
                    transaction,
                    userId,
                    "User authorization assigned",
                    cancellationToken);

                await AuditTrail.WriteAsync(
                    connection,
                    transaction,
                    actorUserId: actorId,
                    targetUserId: userId,
                    action: AuditActions.UserAuthorizationAssigned,
                    details: (roleId ?? roleGroupId)?.ToString(),
                    entityId: userId,
                    cancellationToken);
            },
            cancellationToken);
    }

    public Task<bool> RemoveAsync(Guid userId, Guid? actorId, CancellationToken cancellationToken)
    {
        return connectionFactory.ExecuteInTransactionAsync(
            async (connection, transaction) =>
            {
                var deletedRows = await connection.ExecuteAsync(new CommandDefinition(
                    "DELETE dbo.UserAuthorizationAssignments WHERE UserId = @userId;",
                    new { userId },
                    transaction,
                    cancellationToken: cancellationToken));

                if (deletedRows == 0)
                {
                    return false;
                }

                await BumpSecurityVersionAsync(connection, transaction, userId, cancellationToken);

                await OutboxWriter.EnqueuePermissionInvalidationAsync(
                    connection,
                    transaction,
                    userId,
                    "User authorization removed",
                    cancellationToken);

                await AuditTrail.WriteAsync(
                    connection,
                    transaction,
                    actorUserId: actorId,
                    targetUserId: userId,
                    action: AuditActions.UserAuthorizationRemoved,
                    details: null,
                    entityId: userId,
                    cancellationToken);

                return true;
            },
            cancellationToken);
    }

    private static Task BumpSecurityVersionAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.Users SET SecurityVersion = SecurityVersion + 1 WHERE Id = @userId;",
            new { userId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<bool> ExistsAsync(
        DbConnection connection,
        DbTransaction transaction,
        string countSql,
        Guid id,
        CancellationToken cancellationToken)
    {
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            countSql,
            new { Id = id },
            transaction,
            cancellationToken: cancellationToken));

        return count > 0;
    }
}
