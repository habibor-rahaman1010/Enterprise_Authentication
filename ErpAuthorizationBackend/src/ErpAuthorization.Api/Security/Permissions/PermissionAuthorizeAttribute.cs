using Microsoft.AspNetCore.Authorization;

namespace ErpAuthorization.Api.Security.Permissions;

/// <summary>
/// Protects an action with a permission key, e.g.
/// <c>[PermissionAuthorize(PermissionKeys.RoleCreate)]</c>.
/// The policy is created on the fly by <see cref="PermissionPolicyProvider"/>.
/// </summary>
public sealed class PermissionAuthorizeAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "Permission:";

    public PermissionAuthorizeAttribute(string permissionKey)
    {
        if (string.IsNullOrWhiteSpace(permissionKey))
        {
            throw new ArgumentException("Permission key required.", nameof(permissionKey));
        }

        Policy = PolicyPrefix + permissionKey;
    }
}
