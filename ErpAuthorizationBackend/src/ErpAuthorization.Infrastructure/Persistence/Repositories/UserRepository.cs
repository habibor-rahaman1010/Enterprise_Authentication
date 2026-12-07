using System.Data.Common;
using Dapper;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Users;
using ErpAuthorization.Domain.Auditing;
using ErpAuthorization.Domain.Outbox;
using ErpAuthorization.Domain.Users;
using ErpAuthorization.Infrastructure.Persistence.Outbox;
using Microsoft.Data.SqlClient;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(ISqlConnectionFactory connectionFactory) : IUserRepository
{
    private const string UserNameTakenMessage = "User name already exists.";

    private const string SelectUserAccountSql = """
        SELECT Id, UserName, PasswordHash, IsActive, SecurityVersion
        FROM dbo.Users
        """;

    // ---- Queries ---------------------------------------------------------------------------------

    public async Task<UserAccount?> FindByUserNameAsync(string userName, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<UserAccount>(new CommandDefinition(
            $"{SelectUserAccountSql} WHERE UserName = @userName",
            new { userName },
            cancellationToken: cancellationToken));
    }

    public async Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<UserAccount>(new CommandDefinition(
            $"{SelectUserAccountSql} WHERE Id = @id",
            new { id },
            cancellationToken: cancellationToken));
    }

    public async Task<bool> IsActiveAsync(Guid id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT CAST(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END AS bit)
            FROM dbo.Users
            WHERE Id = @id
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(sql, new { id }, cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<UserListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        const string filter = """
            (@Search IS NULL OR u.UserName LIKE @LikeSearch)
            AND (@IsActive IS NULL OR u.IsActive = @IsActive)
            """;

        const string sql = $"""
            SELECT COUNT_BIG(1)
            FROM dbo.Users u
            WHERE {filter};

            SELECT
                u.Id,
                u.UserName,
                u.IsActive,
                a.RoleId,
                r.RoleName,
                a.RoleGroupId,
                g.GroupName AS RoleGroupName,
                u.CreatedAt
            FROM dbo.Users u
            LEFT JOIN dbo.UserAuthorizationAssignments a ON a.UserId = u.Id
            LEFT JOIN dbo.Roles r ON r.Id = a.RoleId
            LEFT JOIN dbo.RoleGroups g ON g.Id = a.RoleGroupId
            WHERE {filter}
            ORDER BY u.UserName, u.Id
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

        return await connection.QueryPageAsync<UserListItem>(sql, parameters, query, cancellationToken);
    }

    // ---- Commands --------------------------------------------------------------------------------

    public async Task CreateAsync(NewUser user, Guid? actorId, CancellationToken cancellationToken)
    {
        try
        {
            await connectionFactory.ExecuteInTransactionAsync(
                async (connection, transaction) =>
                {
                    await EnsureUserNameIsFreeAsync(connection, transaction, user.UserName, cancellationToken);

                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        INSERT dbo.Users (Id, UserName, PasswordHash)
                        VALUES (@Id, @UserName, @PasswordHash);
                        """,
                        new { user.Id, user.UserName, user.PasswordHash },
                        transaction,
                        cancellationToken: cancellationToken));

                    await AssignInitialAccessAsync(connection, transaction, user, cancellationToken);

                    await AuditTrail.WriteAsync(
                        connection,
                        transaction,
                        actorUserId: actorId,
                        targetUserId: user.Id,
                        action: AuditActions.UserCreated,
                        details: user.UserName,
                        entityId: user.Id,
                        cancellationToken);
                },
                cancellationToken);
        }
        catch (SqlException exception) when (exception.IsUniqueKeyViolation())
        {
            // Two admins created the same user name at the same moment.
            throw new ConflictException(UserNameTakenMessage);
        }
    }

    public Task<bool> SetActiveAsync(Guid id, bool isActive, Guid? actorId, CancellationToken cancellationToken)
    {
        return connectionFactory.ExecuteInTransactionAsync(
            async (connection, transaction) =>
            {
                var userName = await connection.ExecuteScalarAsync<string?>(new CommandDefinition(
                    """
                    UPDATE dbo.Users
                    SET IsActive = @isActive,
                        SecurityVersion = SecurityVersion + 1
                    OUTPUT inserted.UserName
                    WHERE Id = @id;
                    """,
                    new { id, isActive },
                    transaction,
                    cancellationToken: cancellationToken));

                if (userName is null)
                {
                    return false;
                }

                if (!isActive)
                {
                    await RevokeRefreshTokensAsync(connection, transaction, id, cancellationToken);
                    await OutboxWriter.EnqueueForceLogoutAsync(
                        connection,
                        transaction,
                        id,
                        ForceLogoutReasons.Disabled,
                        cancellationToken);
                }

                await OutboxWriter.EnqueuePermissionInvalidationAsync(
                    connection,
                    transaction,
                    id,
                    isActive ? "Account activated" : "Account deactivated",
                    cancellationToken);

                await AuditTrail.WriteAsync(
                    connection,
                    transaction,
                    actorUserId: actorId,
                    targetUserId: id,
                    action: isActive ? AuditActions.UserActivated : AuditActions.UserDeactivated,
                    details: userName,
                    entityId: id,
                    cancellationToken);

                return true;
            },
            cancellationToken);
    }

    public Task<bool> ResetPasswordAsync(
        Guid id,
        string passwordHash,
        bool forceLogout,
        Guid? actorId,
        CancellationToken cancellationToken)
    {
        return connectionFactory.ExecuteInTransactionAsync(
            async (connection, transaction) =>
            {
                var userName = await connection.ExecuteScalarAsync<string?>(new CommandDefinition(
                    """
                    UPDATE dbo.Users
                    SET PasswordHash = @passwordHash,
                        SecurityVersion = SecurityVersion + 1
                    OUTPUT inserted.UserName
                    WHERE Id = @id;
                    """,
                    new { id, passwordHash },
                    transaction,
                    cancellationToken: cancellationToken));

                if (userName is null)
                {
                    return false;
                }

                // Every device must sign in again with the new password.
                await RevokeRefreshTokensAsync(connection, transaction, id, cancellationToken);

                if (forceLogout)
                {
                    await OutboxWriter.EnqueueForceLogoutAsync(
                        connection,
                        transaction,
                        id,
                        ForceLogoutReasons.PasswordReset,
                        cancellationToken);
                }

                await AuditTrail.WriteAsync(
                    connection,
                    transaction,
                    actorUserId: actorId,
                    targetUserId: id,
                    action: AuditActions.UserPasswordReset,
                    details: userName,
                    entityId: id,
                    cancellationToken);

                return true;
            },
            cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid? actorId, CancellationToken cancellationToken)
    {
        try
        {
            return await connectionFactory.ExecuteInTransactionAsync(
                async (connection, transaction) =>
                {
                    var userName = await connection.ExecuteScalarAsync<string?>(new CommandDefinition(
                        "SELECT UserName FROM dbo.Users WHERE Id = @id",
                        new { id },
                        transaction,
                        cancellationToken: cancellationToken));

                    if (userName is null)
                    {
                        return false;
                    }

                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        DELETE dbo.RefreshTokens WHERE UserId = @id;
                        DELETE dbo.UserAuthorizationAssignments WHERE UserId = @id;
                        DELETE dbo.Users WHERE Id = @id;
                        """,
                        new { id },
                        transaction,
                        cancellationToken: cancellationToken));

                    await OutboxWriter.EnqueuePermissionInvalidationAsync(
                        connection,
                        transaction,
                        id,
                        "Account deleted",
                        cancellationToken);

                    await OutboxWriter.EnqueueForceLogoutAsync(
                        connection,
                        transaction,
                        id,
                        ForceLogoutReasons.Deleted,
                        cancellationToken);

                    // The user name is kept in Details because the user row is gone.
                    await AuditTrail.WriteAsync(
                        connection,
                        transaction,
                        actorUserId: actorId,
                        targetUserId: id,
                        action: AuditActions.UserDeleted,
                        details: userName,
                        entityId: id,
                        cancellationToken);

                    return true;
                },
                cancellationToken);
        }
        catch (SqlException exception) when (exception.IsForeignKeyViolation())
        {
            throw new ConflictException(
                "This user is referenced by other records. Deactivate the user instead of deleting.");
        }
    }

    // ---- Helpers ---------------------------------------------------------------------------------

    private static async Task EnsureUserNameIsFreeAsync(
        DbConnection connection,
        DbTransaction transaction,
        string userName,
        CancellationToken cancellationToken)
    {
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(1) FROM dbo.Users WHERE UserName = @userName",
            new { userName },
            transaction,
            cancellationToken: cancellationToken));

        if (count > 0)
        {
            throw new ConflictException(UserNameTakenMessage);
        }
    }

    private static async Task AssignInitialAccessAsync(
        DbConnection connection,
        DbTransaction transaction,
        NewUser user,
        CancellationToken cancellationToken)
    {
        if (user.RoleId is Guid roleId)
        {
            await EnsureActiveAsync(connection, transaction, "dbo.Roles", roleId, "Active role not found.", cancellationToken);

            await connection.ExecuteAsync(new CommandDefinition(
                "INSERT dbo.UserAuthorizationAssignments (UserId, RoleId) VALUES (@UserId, @RoleId);",
                new { UserId = user.Id, RoleId = roleId },
                transaction,
                cancellationToken: cancellationToken));
        }
        else if (user.RoleGroupId is Guid roleGroupId)
        {
            await EnsureActiveAsync(connection, transaction, "dbo.RoleGroups", roleGroupId, "Active role group not found.", cancellationToken);

            await connection.ExecuteAsync(new CommandDefinition(
                "INSERT dbo.UserAuthorizationAssignments (UserId, RoleGroupId) VALUES (@UserId, @RoleGroupId);",
                new { UserId = user.Id, RoleGroupId = roleGroupId },
                transaction,
                cancellationToken: cancellationToken));
        }
    }

    /// <param name="table">A trusted, hard-coded table name (never user input).</param>
    private static async Task EnsureActiveAsync(
        DbConnection connection,
        DbTransaction transaction,
        string table,
        Guid id,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"SELECT COUNT(1) FROM {table} WHERE Id = @id AND IsActive = 1",
            new { id },
            transaction,
            cancellationToken: cancellationToken));

        if (count == 0)
        {
            throw new ValidationException(errorMessage);
        }
    }

    private static Task RevokeRefreshTokensAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.RefreshTokens
            SET RevokedAt = SYSUTCDATETIME()
            WHERE UserId = @userId AND RevokedAt IS NULL;
            """,
            new { userId },
            transaction,
            cancellationToken: cancellationToken));
    }
}
