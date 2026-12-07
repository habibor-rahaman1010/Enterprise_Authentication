using System.Data.Common;
using Dapper;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.RoleGroups;
using ErpAuthorization.Domain.Auditing;
using ErpAuthorization.Domain.Outbox;
using Microsoft.Data.SqlClient;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

internal sealed class RoleGroupRepository(ISqlConnectionFactory connectionFactory) : IRoleGroupRepository
{
    // ---- Queries ---------------------------------------------------------------------------------

    public async Task<PagedResult<RoleGroupListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        const string filter = """
            (@Search IS NULL OR GroupCode LIKE @LikeSearch OR GroupName LIKE @LikeSearch)
            AND (@IsActive IS NULL OR IsActive = @IsActive)
            """;

        const string sql = $"""
            SELECT COUNT_BIG(1)
            FROM dbo.RoleGroups
            WHERE {filter};

            SELECT Id, GroupCode, GroupName, IsActive
            FROM dbo.RoleGroups
            WHERE {filter}
            ORDER BY GroupName, Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var search = query.NormalizedSearch;

        var parameters = new
        {
            Search = search,
            LikeSearch = SqlExtensions.ToContainsPattern(search),
            query.IsActive,
            query.Offset,
            PageSize = query.SafePageSize,
        };

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.QueryPageAsync<RoleGroupListItem>(sql, parameters, query, cancellationToken);
    }

    public async Task<RoleGroupDetail?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT Id, GroupCode, GroupName, IsActive
            FROM dbo.RoleGroups
            WHERE Id = @id;

            SELECT RoleId
            FROM dbo.RoleGroupRoles
            WHERE RoleGroupId = @id;
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        using var results = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, new { id }, cancellationToken: cancellationToken));

        var group = await results.ReadSingleOrDefaultAsync<RoleGroupListItem>();

        if (group is null)
        {
            return null;
        }

        var roleIds = (await results.ReadAsync<Guid>()).AsList();

        return new RoleGroupDetail(group.Id, group.GroupCode, group.GroupName, group.IsActive, roleIds);
    }

    // ---- Commands --------------------------------------------------------------------------------

    public async Task CreateAsync(
        Guid id,
        CreateRoleGroupRequest request,
        Guid? actorId,
        CancellationToken cancellationToken)
    {
        try
        {
            await connectionFactory.ExecuteInTransactionAsync(
                async (connection, transaction) =>
                {
                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        INSERT dbo.RoleGroups (Id, GroupCode, GroupName)
                        VALUES (@Id, @GroupCode, @GroupName);
                        """,
                        new { Id = id, request.GroupCode, request.GroupName },
                        transaction,
                        cancellationToken: cancellationToken));

                    await ReplaceRolesAsync(connection, transaction, id, request.RoleIds ?? [], cancellationToken);

                    await AuditTrail.WriteAsync(
                        connection,
                        transaction,
                        actorUserId: actorId,
                        targetUserId: null,
                        action: AuditActions.RoleGroupCreated,
                        details: id.ToString(),
                        entityId: id,
                        cancellationToken);
                },
                cancellationToken);
        }
        catch (SqlException exception) when (exception.IsUniqueKeyViolation())
        {
            throw new ConflictException("A role group with this code already exists.");
        }
    }

    public Task<bool> UpdateAsync(
        Guid id,
        UpdateRoleGroupRequest request,
        Guid? actorId,
        CancellationToken cancellationToken)
    {
        return connectionFactory.ExecuteInTransactionAsync(
            async (connection, transaction) =>
            {
                var updatedRows = await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.RoleGroups
                    SET GroupName = @GroupName,
                        IsActive = @IsActive
                    WHERE Id = @Id;
                    """,
                    new { Id = id, request.GroupName, request.IsActive },
                    transaction,
                    cancellationToken: cancellationToken));

                if (updatedRows == 0)
                {
                    return false;
                }

                await ReplaceRolesAsync(connection, transaction, id, request.RoleIds ?? [], cancellationToken);
                await InvalidateUsersOfGroupAsync(connection, transaction, id, cancellationToken);

                await AuditTrail.WriteAsync(
                    connection,
                    transaction,
                    actorUserId: actorId,
                    targetUserId: null,
                    action: AuditActions.RoleGroupUpdated,
                    details: id.ToString(),
                    entityId: id,
                    cancellationToken);

                return true;
            },
            cancellationToken);
    }

    // ---- Helpers ---------------------------------------------------------------------------------

    /// <summary>
    /// Replaces the group's role list. Unknown or inactive roles are rejected.
    /// </summary>
    private static async Task ReplaceRolesAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid groupId,
        IReadOnlyList<Guid> roleIds,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE dbo.RoleGroupRoles WHERE RoleGroupId = @groupId;",
            new { groupId },
            transaction,
            cancellationToken: cancellationToken));

        var distinctRoleIds = roleIds.Distinct().ToList();

        foreach (var roleId in distinctRoleIds)
        {
            // Inserts nothing when the role does not exist or is inactive (detected below).
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT dbo.RoleGroupRoles (RoleGroupId, RoleId)
                SELECT @groupId, @roleId
                WHERE EXISTS (SELECT 1 FROM dbo.Roles WHERE Id = @roleId AND IsActive = 1);
                """,
                new { groupId, roleId },
                transaction,
                cancellationToken: cancellationToken));
        }

        var storedCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM dbo.RoleGroupRoles WHERE RoleGroupId = @groupId;",
            new { groupId },
            transaction,
            cancellationToken: cancellationToken));

        if (storedCount != distinctRoleIds.Count)
        {
            throw new ValidationException("One or more roles are invalid or inactive.");
        }
    }

    /// <summary>
    /// Every user assigned to the group gets a new security version and a cache-invalidation outbox event.
    /// </summary>
    private static Task InvalidateUsersOfGroupAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid groupId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE u
            SET SecurityVersion = SecurityVersion + 1
            FROM dbo.Users u
            JOIN dbo.UserAuthorizationAssignments a ON a.UserId = u.Id
            WHERE a.RoleGroupId = @groupId;

            UPDATE dbo.UserAuthorizationAssignments
            SET AuthorizationVersion = AuthorizationVersion + 1
            WHERE RoleGroupId = @groupId;

            INSERT dbo.OutboxEvents (EventType, UserId, Payload)
            SELECT @EventType, UserId, 'Role group changed'
            FROM dbo.UserAuthorizationAssignments
            WHERE RoleGroupId = @groupId;
            """;

        return connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { groupId, EventType = OutboxEventTypes.UserPermissionInvalidation },
            transaction,
            cancellationToken: cancellationToken));
    }
}
