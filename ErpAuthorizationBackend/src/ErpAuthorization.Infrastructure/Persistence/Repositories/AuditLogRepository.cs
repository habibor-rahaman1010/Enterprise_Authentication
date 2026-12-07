using Dapper;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.AuditLogs;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

internal sealed class AuditLogRepository(ISqlConnectionFactory connectionFactory) : IAuditLogRepository
{
    public async Task WriteAsync(
        Guid? actorUserId,
        Guid? targetUserId,
        string action,
        string? details,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT dbo.AuthorizationAuditLogs (ActorUserId, TargetUserId, Action, Details)
            VALUES (@actorUserId, @targetUserId, @action, @details);
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { actorUserId, targetUserId, action, details },
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<AuditLogItem>> GetPagedAsync(AuditLogQuery query, CancellationToken cancellationToken)
    {
        const string filter = """
            (@Action IS NULL OR l.Action = @Action)
            AND (@From IS NULL OR l.CreatedAt >= @From)
            AND (@To IS NULL OR l.CreatedAt <= @To)
            AND (@Search IS NULL
                 OR l.Action LIKE @LikeSearch
                 OR actorUser.UserName LIKE @LikeSearch
                 OR targetUser.UserName LIKE @LikeSearch
                 OR l.Details LIKE @LikeSearch)
            """;

        // For role / role group changes, Details holds the entity id; we show its current name.
        const string sql = $"""
            SELECT COUNT_BIG(1)
            FROM dbo.AuthorizationAuditLogs l
            LEFT JOIN dbo.Users actorUser ON actorUser.Id = l.ActorUserId
            LEFT JOIN dbo.Users targetUser ON targetUser.Id = l.TargetUserId
            WHERE {filter};

            SELECT
                l.Id,
                l.ActorUserId,
                actorUser.UserName AS ActorUserName,
                l.TargetUserId,
                targetUser.UserName AS TargetUserName,
                l.Action,
                l.Details,
                COALESCE(r.RoleName, g.GroupName) AS EntityName,
                l.CreatedAt
            FROM dbo.AuthorizationAuditLogs l
            LEFT JOIN dbo.Users actorUser ON actorUser.Id = l.ActorUserId
            LEFT JOIN dbo.Users targetUser ON targetUser.Id = l.TargetUserId
            LEFT JOIN dbo.Roles r ON r.Id = TRY_CAST(l.Details AS UNIQUEIDENTIFIER)
            LEFT JOIN dbo.RoleGroups g ON g.Id = TRY_CAST(l.Details AS UNIQUEIDENTIFIER)
            WHERE {filter}
            ORDER BY l.CreatedAt DESC, l.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var search = query.NormalizedSearch;

        var parameters = new
        {
            Action = query.NormalizedAction,
            query.From,
            query.To,
            Search = search,
            LikeSearch = SqlExtensions.ToContainsPattern(search),
            query.Offset,
            PageSize = query.SafePageSize,
        };

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.QueryPageAsync<AuditLogItem>(sql, parameters, query, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetActionsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT DISTINCT Action
            FROM dbo.AuthorizationAuditLogs
            ORDER BY Action
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var actions = await connection.QueryAsync<string>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return actions.AsList();
    }
}
