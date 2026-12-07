using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Abstractions.Realtime;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Common.Security;
using ErpAuthorization.Domain.Authorization;

namespace ErpAuthorization.Application.Features.Roles;

public interface IRoleService
{
    Task<PagedResult<RoleListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken);

    /// <exception cref="NotFoundException"/>
    Task<RoleDetail> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <returns>The id of the new role.</returns>
    Task<Guid> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken);

    /// <exception cref="NotFoundException"/>
    Task UpdateAsync(Guid id, UpdateRoleRequest request, CancellationToken cancellationToken);
}

public sealed class RoleService(
    IRoleRepository roles,
    ICurrentUser currentUser,
    IOutboxSignal outboxSignal) : IRoleService
{
    public Task<PagedResult<RoleListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        return roles.GetPagedAsync(query, cancellationToken);
    }

    public async Task<RoleDetail> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var role = await roles.GetByIdAsync(id, cancellationToken);

        return role ?? throw new NotFoundException("Role not found.");
    }

    public async Task<Guid> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RoleCode) || string.IsNullOrWhiteSpace(request.RoleName))
        {
            throw new ValidationException("RoleCode and RoleName are required.");
        }

        var normalized = request with { Permissions = request.Permissions ?? [] };
        EnsureDataScopesAreValid(normalized.Permissions!);

        var id = Guid.NewGuid();
        await roles.CreateAsync(id, normalized, currentUser.UserId, cancellationToken);

        outboxSignal.Notify();
        return id;
    }

    public async Task UpdateAsync(Guid id, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        var normalized = request with { Permissions = request.Permissions ?? [] };
        EnsureDataScopesAreValid(normalized.Permissions!);

        var found = await roles.UpdateAsync(id, normalized, currentUser.UserId, cancellationToken);

        if (!found)
        {
            throw new NotFoundException("Role not found.");
        }

        outboxSignal.Notify();
    }

    private static void EnsureDataScopesAreValid(IEnumerable<RolePermissionInput> permissions)
    {
        foreach (var permission in permissions)
        {
            if (!DataScope.IsValid(permission.DataScope))
            {
                throw new ValidationException($"Invalid data scope: {permission.DataScope}");
            }
        }
    }
}
