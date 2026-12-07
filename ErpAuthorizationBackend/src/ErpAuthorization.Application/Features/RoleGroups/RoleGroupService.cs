using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Abstractions.Realtime;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Common.Security;

namespace ErpAuthorization.Application.Features.RoleGroups;

public interface IRoleGroupService
{
    Task<PagedResult<RoleGroupListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken);

    /// <exception cref="NotFoundException"/>
    Task<RoleGroupDetail> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <returns>The id of the new role group.</returns>
    Task<Guid> CreateAsync(CreateRoleGroupRequest request, CancellationToken cancellationToken);

    /// <exception cref="NotFoundException"/>
    Task UpdateAsync(Guid id, UpdateRoleGroupRequest request, CancellationToken cancellationToken);
}

public sealed class RoleGroupService(
    IRoleGroupRepository roleGroups,
    ICurrentUser currentUser,
    IOutboxSignal outboxSignal) : IRoleGroupService
{
    public Task<PagedResult<RoleGroupListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        return roleGroups.GetPagedAsync(query, cancellationToken);
    }

    public async Task<RoleGroupDetail> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var group = await roleGroups.GetByIdAsync(id, cancellationToken);

        return group ?? throw new NotFoundException("Role group not found.");
    }

    public async Task<Guid> CreateAsync(CreateRoleGroupRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.GroupCode) || string.IsNullOrWhiteSpace(request.GroupName))
        {
            throw new ValidationException("GroupCode and GroupName are required.");
        }

        var normalized = request with { RoleIds = request.RoleIds ?? [] };

        var id = Guid.NewGuid();
        await roleGroups.CreateAsync(id, normalized, currentUser.UserId, cancellationToken);

        outboxSignal.Notify();
        return id;
    }

    public async Task UpdateAsync(Guid id, UpdateRoleGroupRequest request, CancellationToken cancellationToken)
    {
        var normalized = request with { RoleIds = request.RoleIds ?? [] };

        var found = await roleGroups.UpdateAsync(id, normalized, currentUser.UserId, cancellationToken);

        if (!found)
        {
            throw new NotFoundException("Role group not found.");
        }

        outboxSignal.Notify();
    }
}
