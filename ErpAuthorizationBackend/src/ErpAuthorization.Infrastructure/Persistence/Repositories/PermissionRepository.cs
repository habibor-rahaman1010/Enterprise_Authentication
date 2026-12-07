using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Permissions;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

internal sealed class PermissionRepository(ISqlConnectionFactory connectionFactory) : IPermissionRepository
{
    public async Task<PagedResult<PermissionListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        // Only permissions whose module, resource and permission row are all active are listed.
        const string from = """
            FROM dbo.Permissions p
            JOIN dbo.Resources r ON r.Id = p.ResourceId
            JOIN dbo.Modules m ON m.Id = r.ModuleId
            JOIN dbo.Actions a ON a.Id = p.ActionId
            WHERE p.IsActive = 1
              AND r.IsActive = 1
              AND m.IsActive = 1
              AND (@Search IS NULL
                   OR p.PermissionKey LIKE @LikeSearch
                   OR m.ModuleName LIKE @LikeSearch
                   OR r.ResourceName LIKE @LikeSearch
                   OR a.ActionName LIKE @LikeSearch)
            """;

        const string sql = $"""
            SELECT COUNT_BIG(1)
            {from};

            SELECT p.Id, p.PermissionKey, m.ModuleName, r.ResourceName, a.ActionName
            {from}
            ORDER BY m.ModuleName, r.ResourceName, a.ActionName, p.Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var search = query.NormalizedSearch;

        var parameters = new
        {
            Search = search,
            LikeSearch = SqlExtensions.ToContainsPattern(search),
            query.Offset,
            PageSize = query.SafePageSize,
        };

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.QueryPageAsync<PermissionListItem>(sql, parameters, query, cancellationToken);
    }
}
