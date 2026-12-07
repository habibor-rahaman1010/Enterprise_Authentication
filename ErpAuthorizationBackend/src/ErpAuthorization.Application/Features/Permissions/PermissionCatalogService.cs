using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Common.Paging;

namespace ErpAuthorization.Application.Features.Permissions;

public interface IPermissionCatalogService
{
    Task<PagedResult<PermissionListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken);
}

/// <summary>
/// Read-only access to the permission catalog.
/// </summary>
public sealed class PermissionCatalogService(IPermissionRepository permissions) : IPermissionCatalogService
{
    public Task<PagedResult<PermissionListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        return permissions.GetPagedAsync(query, cancellationToken);
    }
}
