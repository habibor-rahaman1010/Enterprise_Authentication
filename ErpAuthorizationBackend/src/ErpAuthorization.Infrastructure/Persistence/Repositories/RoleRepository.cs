using System.Data.Common;
using Dapper;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Roles;
using ErpAuthorization.Domain.Auditing;
using ErpAuthorization.Domain.Outbox;
using Microsoft.Data.SqlClient;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

internal sealed class RoleRepository(ISqlConnectionFactory connectionFactory) : IRoleRepository
{
    // ---- Queries ---------------------------------------------------------------------------------

    public async Task<PagedResult<RoleListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        const string filter = """
            (@Search IS NULL
                OR RoleCode LIKE @LikeSearch
                OR RoleName LIKE @LikeSearch
                OR Description LIKE @LikeSearch)
            AND (@IsActive IS NULL OR IsActive = @IsActive)
            """;

        const string sql = $"""
            SELECT COUNT_BIG(1)
            FROM dbo.Roles
            WHERE {filter};

            SELECT Id, RoleCode, RoleName, Description, IsActive
            FROM dbo.Roles
            WHERE {filter}
            ORDER BY RoleName, Id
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

        return await connection.QueryPageAsync<RoleListItem>(sql, parameters, query, cancellationToken);
    }

    public async Task<RoleDetail?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT Id, RoleCode, RoleName, Description, IsActive
            FROM dbo.Roles
            WHERE Id = @id;

            SELECT rp.PermissionId, p.PermissionKey, rp.DataScope
            FROM dbo.RolePermissions rp
            JOIN dbo.Permissions p ON p.Id = rp.PermissionId AND p.IsActive = 1
            WHERE rp.RoleId = @id
            ORDER BY p.PermissionKey;
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        using var results = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, new { id }, cancellationToken: cancellationToken));

        var role = await results.ReadSingleOrDefaultAsync<RoleListItem>();

        if (role is null)
        {
            return null;
        }

        var permissions = (await results.ReadAsync<RolePermissionDetail>()).AsList();

        return new RoleDetail(role.Id, role.RoleCode, role.RoleName, role.Description, role.IsActive, permissions);
    }

    // ---- Commands --------------------------------------------------------------------------------

    public async Task CreateAsync(
        Guid id,
        CreateRoleRequest request,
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
                        INSERT dbo.Roles (Id, RoleCode, RoleName, Description)
                        VALUES (@Id, @RoleCode, @RoleName, @Description);
                        """,
                        new { Id = id, request.RoleCode, request.RoleName, request.Description },
                        transaction,
                        cancellationToken: cancellationToken));

                    await ReplacePermissionsAsync(connection, transaction, id, request.Permissions ?? [], cancellationToken);

                    await AuditTrail.WriteAsync(
                        connection,
                        transaction,
                        actorUserId: actorId,
                        targetUserId: null,
                        action: AuditActions.RoleCreated,
                        details: id.ToString(),
                        entityId: id,
                        cancellationToken);
                },
                cancellationToken);
        }
        catch (SqlException exception) when (exception.IsUniqueKeyViolation())
        {
            throw new ConflictException("A role with this code already exists.");
        }
    }

    public Task<bool> UpdateAsync(
        Guid id,
        UpdateRoleRequest request,
        Guid? actorId,
        CancellationToken cancellationToken)
    {
        return connectionFactory.ExecuteInTransactionAsync(
            async (connection, transaction) =>
            {
                var updatedRows = await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.Roles
                    SET RoleName = @RoleName,
                        Description = @Description,
                        IsActive = @IsActive
                    WHERE Id = @Id;
                    """,
                    new { Id = id, request.RoleName, request.Description, request.IsActive },
                    transaction,
                    cancellationToken: cancellationToken));

                if (updatedRows == 0)
                {
                    return false;
                }

                await ReplacePermissionsAsync(connection, transaction, id, request.Permissions ?? [], cancellationToken);
                await InvalidateUsersOfRoleAsync(connection, transaction, id, cancellationToken);

                await AuditTrail.WriteAsync(
                    connection,
                    transaction,
                    actorUserId: actorId,
                    targetUserId: null,
                    action: AuditActions.RoleUpdated,
                    details: id.ToString(),
                    entityId: id,
                    cancellationToken);

                return true;
            },
            cancellationToken);
    }

    // ---- Helpers ---------------------------------------------------------------------------------

    /// <summary>
    /// Replaces the role's permission list. Unknown or inactive permissions are rejected.
    /// </summary>
    private static async Task ReplacePermissionsAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid roleId,
        IReadOnlyList<RolePermissionInput> permissions,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE dbo.RolePermissions WHERE RoleId = @roleId;",
            new { roleId },
            transaction,
            cancellationToken: cancellationToken));

        var distinctPermissions = permissions.DistinctBy(permission => permission.PermissionId).ToList();

        foreach (var permission in distinctPermissions)
        {
            // Inserts nothing when the permission does not exist or is inactive (detected below).
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT dbo.RolePermissions (RoleId, PermissionId, DataScope)
                SELECT @roleId, @PermissionId, @DataScope
                WHERE EXISTS (SELECT 1 FROM dbo.Permissions WHERE Id = @PermissionId AND IsActive = 1);
                """,
                new { roleId, permission.PermissionId, permission.DataScope },
                transaction,
                cancellationToken: cancellationToken));
        }

        var storedCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM dbo.RolePermissions WHERE RoleId = @roleId;",
            new { roleId },
            transaction,
            cancellationToken: cancellationToken));

        if (storedCount != distinctPermissions.Count)
        {
            throw new ValidationException("One or more permissions are invalid or inactive.");
        }
    }

    /// <summary>
    /// Every user that holds the role - directly or through a role group - gets a new security version
    /// and a cache-invalidation outbox event.
    /// </summary>
    private static Task InvalidateUsersOfRoleAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid roleId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            DECLARE @Affected TABLE (UserId UNIQUEIDENTIFIER PRIMARY KEY);

            INSERT @Affected (UserId)
            SELECT DISTINCT a.UserId
            FROM dbo.UserAuthorizationAssignments a
            WHERE a.RoleId = @roleId
               OR a.RoleGroupId IN (SELECT RoleGroupId FROM dbo.RoleGroupRoles WHERE RoleId = @roleId);

            UPDATE u
            SET SecurityVersion = SecurityVersion + 1
            FROM dbo.Users u
            JOIN @Affected x ON x.UserId = u.Id;

            UPDATE a
            SET AuthorizationVersion = AuthorizationVersion + 1
            FROM dbo.UserAuthorizationAssignments a
            JOIN @Affected x ON x.UserId = a.UserId;

            INSERT dbo.OutboxEvents (EventType, UserId, Payload)
            SELECT @EventType, UserId, 'Role permissions changed'
            FROM @Affected;
            """;

        return connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { roleId, EventType = OutboxEventTypes.UserPermissionInvalidation },
            transaction,
            cancellationToken: cancellationToken));
    }
}
