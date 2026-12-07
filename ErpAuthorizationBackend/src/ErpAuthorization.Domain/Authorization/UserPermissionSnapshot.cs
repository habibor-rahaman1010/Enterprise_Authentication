namespace ErpAuthorization.Domain.Authorization;

/// <summary>
/// Everything the request pipeline needs to authorize a user, loaded once and cached (memory + Redis).
/// </summary>
/// <remarks>
/// This type is serialized to Redis with System.Text.Json.
/// Do not rename its properties without flushing the "erp:authz:user:*" keys.
/// </remarks>
public sealed class UserPermissionSnapshot
{
    public Guid UserId { get; set; }

    /// <summary>UserAuthorizationAssignments.AuthorizationVersion at load time.</summary>
    public long Version { get; set; }

    /// <summary>Users.SecurityVersion at load time (used by the optional "Strict" cache mode).</summary>
    public long SecurityVersion { get; set; }

    /// <summary>
    /// False for deactivated AND unknown users, so the request pipeline needs no extra "is active" query.
    /// </summary>
    public bool IsActive { get; set; }

    public HashSet<string> Permissions { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Permission key -> data scope.</summary>
    public Dictionary<string, string> Scopes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A snapshot for an unknown user: inactive, no permissions.</summary>
    public static UserPermissionSnapshot Empty(Guid userId) => new() { UserId = userId };

    public bool HasPermission(string permissionKey) => IsActive && Permissions.Contains(permissionKey);

    public void Grant(PermissionGrant grant)
    {
        Permissions.Add(grant.PermissionKey);
        Scopes.TryAdd(grant.PermissionKey, grant.DataScope);
    }

    /// <summary>
    /// System.Text.Json creates the collections with the DEFAULT (case-sensitive) comparer.
    /// Call this after deserializing to restore case-insensitive lookups.
    /// </summary>
    public UserPermissionSnapshot Normalize()
    {
        Permissions = new HashSet<string>(Permissions, StringComparer.OrdinalIgnoreCase);
        Scopes = new Dictionary<string, string>(Scopes, StringComparer.OrdinalIgnoreCase);
        return this;
    }
}
