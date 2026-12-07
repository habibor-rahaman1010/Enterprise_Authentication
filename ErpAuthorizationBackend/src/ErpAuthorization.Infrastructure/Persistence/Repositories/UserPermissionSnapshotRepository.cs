using Dapper;
using ErpAuthorization.Domain.Authorization;
using ErpAuthorization.Domain.Users;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

/// <summary>
/// Loads the data behind <see cref="UserPermissionSnapshot"/>. Used only by the permission cache.
/// </summary>
internal sealed class UserPermissionSnapshotRepository(ISqlConnectionFactory connectionFactory)
{
    /// <summary>
    /// Never returns null: unknown or inactive users get a snapshot with IsActive = false and no permissions.
    /// </summary>
    public async Task<UserPermissionSnapshot> LoadAsync(Guid userId, CancellationToken cancellationToken)
    {
        const string headerSql = """
            SELECT u.IsActive, u.SecurityVersion, a.RoleId, a.RoleGroupId, a.AuthorizationVersion
            FROM dbo.Users u
            LEFT JOIN dbo.UserAuthorizationAssignments a ON a.UserId = u.Id
            WHERE u.Id = @userId
            """;

        // A permission granted by several roles keeps its WIDEST data scope (Own < Team < Branch < Company < All).
        const string grantsSql = """
            SELECT
                p.PermissionKey,
                CASE MAX(CASE rp.DataScope
                            WHEN 'All' THEN 5
                            WHEN 'Company' THEN 4
                            WHEN 'Branch' THEN 3
                            WHEN 'Team' THEN 2
                            ELSE 1
                         END)
                    WHEN 5 THEN 'All'
                    WHEN 4 THEN 'Company'
                    WHEN 3 THEN 'Branch'
                    WHEN 2 THEN 'Team'
                    ELSE 'Own'
                END AS DataScope
            FROM dbo.RolePermissions rp
            JOIN dbo.Permissions p ON p.Id = rp.PermissionId AND p.IsActive = 1
            JOIN dbo.Roles r ON r.Id = rp.RoleId AND r.IsActive = 1
            WHERE (
                    (@RoleId IS NOT NULL AND r.Id = @RoleId)
                    OR (@RoleGroupId IS NOT NULL
                        AND r.Id IN (SELECT RoleId FROM dbo.RoleGroupRoles WHERE RoleGroupId = @RoleGroupId))
                  )
              AND (@RoleGroupId IS NULL
                   OR EXISTS (SELECT 1 FROM dbo.RoleGroups g WHERE g.Id = @RoleGroupId AND g.IsActive = 1))
            GROUP BY p.PermissionKey
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var header = await connection.QuerySingleOrDefaultAsync<SnapshotHeader>(
            new CommandDefinition(headerSql, new { userId }, cancellationToken: cancellationToken));

        var snapshot = UserPermissionSnapshot.Empty(userId);

        if (header is null)
        {
            return snapshot;
        }

        snapshot.IsActive = header.IsActive;
        snapshot.SecurityVersion = header.SecurityVersion;
        snapshot.Version = header.AuthorizationVersion ?? 0;

        var hasAssignment = header.RoleId is not null || header.RoleGroupId is not null;

        if (!header.IsActive || !hasAssignment)
        {
            return snapshot;
        }

        var grants = await connection.QueryAsync<PermissionGrant>(new CommandDefinition(
            grantsSql,
            new { header.RoleId, header.RoleGroupId },
            cancellationToken: cancellationToken));

        foreach (var grant in grants)
        {
            snapshot.Grant(grant);
        }

        return snapshot;
    }

    public async Task<UserSecurityState?> GetSecurityStateAsync(Guid userId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT IsActive, SecurityVersion FROM dbo.Users WHERE Id = @userId";

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<UserSecurityState>(
            new CommandDefinition(sql, new { userId }, cancellationToken: cancellationToken));
    }

    private sealed class SnapshotHeader
    {
        public bool IsActive { get; set; }

        public long SecurityVersion { get; set; }

        public Guid? RoleId { get; set; }

        public Guid? RoleGroupId { get; set; }

        public long? AuthorizationVersion { get; set; }
    }
}
