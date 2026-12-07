using ErpAuthorization.Application.Abstractions.Caching;

namespace ErpAuthorization.Application.Features.Authorization;

/// <summary>
/// Zero database queries in the normal case: the active flag and the permissions come from the
/// cached snapshot, and the ABAC policies come from memory.
/// </summary>
public sealed class PermissionChecker(
    IUserPermissionCache permissionCache,
    IAbacEvaluator abacEvaluator) : IPermissionChecker
{
    public async Task<bool> HasPermissionAsync(
        Guid userId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        // 1) RBAC: does one of the user's roles grant the permission?
        var snapshot = await permissionCache.GetAsync(userId, cancellationToken);

        if (snapshot is null || !snapshot.HasPermission(permissionKey))
        {
            return false;
        }

        // 2) ABAC: do the attribute policies of this permission allow it for this user?
        return await abacEvaluator.IsAllowedAsync(userId, permissionKey, cancellationToken);
    }
}
