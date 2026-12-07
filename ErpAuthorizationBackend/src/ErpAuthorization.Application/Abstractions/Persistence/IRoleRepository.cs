using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Roles;

namespace ErpAuthorization.Application.Abstractions.Persistence;

public interface IRoleRepository
{
    Task<PagedResult<RoleListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken);

    Task<RoleDetail?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <exception cref="Common.Exceptions.ConflictException">The role code is taken.</exception>
    /// <exception cref="Common.Exceptions.ValidationException">A permission is missing or inactive.</exception>
    Task CreateAsync(Guid id, CreateRoleRequest request, Guid? actorId, CancellationToken cancellationToken);

    /// <summary>Also invalidates the cached permissions of every user that holds the role.</summary>
    /// <returns>False when the role does not exist.</returns>
    /// <exception cref="Common.Exceptions.ValidationException">A permission is missing or inactive.</exception>
    Task<bool> UpdateAsync(Guid id, UpdateRoleRequest request, Guid? actorId, CancellationToken cancellationToken);
}
