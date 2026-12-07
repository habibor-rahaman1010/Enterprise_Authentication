using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Permissions;

namespace ErpAuthorization.Application.Abstractions.Persistence;

/// <summary>
/// The read-only permission catalog that roles are built from.
/// </summary>
public interface IPermissionRepository
{
    Task<PagedResult<PermissionListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken);
}
