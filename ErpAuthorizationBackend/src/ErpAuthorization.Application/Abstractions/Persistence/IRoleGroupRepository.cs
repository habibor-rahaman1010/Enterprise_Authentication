using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.RoleGroups;

namespace ErpAuthorization.Application.Abstractions.Persistence;

public interface IRoleGroupRepository
{
    Task<PagedResult<RoleGroupListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken);

    Task<RoleGroupDetail?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <exception cref="Common.Exceptions.ConflictException">The group code is taken.</exception>
    /// <exception cref="Common.Exceptions.ValidationException">A role is missing or inactive.</exception>
    Task CreateAsync(Guid id, CreateRoleGroupRequest request, Guid? actorId, CancellationToken cancellationToken);

    /// <summary>Also invalidates the cached permissions of every user assigned to the group.</summary>
    /// <returns>False when the group does not exist.</returns>
    /// <exception cref="Common.Exceptions.ValidationException">A role is missing or inactive.</exception>
    Task<bool> UpdateAsync(
        Guid id,
        UpdateRoleGroupRequest request,
        Guid? actorId,
        CancellationToken cancellationToken);
}
