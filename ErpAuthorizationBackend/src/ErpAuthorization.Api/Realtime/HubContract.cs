namespace ErpAuthorization.Api.Realtime;

/// <summary>
/// SignalR group names. Keep in sync with the Angular client.
/// </summary>
public static class HubGroups
{
    /// <summary>Users that hold any "Authorization.*" permission. They receive list-invalidation pings.</summary>
    public const string AuthorizationAdmins = "authorization-admins";

    /// <summary>The private group of one user (all of the user's tabs and devices).</summary>
    public static string User(Guid userId) => $"user:{userId:N}";
}

/// <summary>
/// Client method names. Keep in sync with src/app/core/realtime/authorization-realtime.service.ts.
/// </summary>
public static class HubEvents
{
    /// <summary>Sent to ONE user when their effective permissions changed. The client re-fetches /api/auth/me.</summary>
    public const string PermissionsChanged = "permissionsChanged";

    /// <summary>Sent to authorization admins when a role / group / assignment list changed. The client re-fetches the list.</summary>
    public const string EntityChanged = "entityChanged";

    /// <summary>Sent to ONE user when their account was disabled / deleted / password reset. The client signs out.</summary>
    public const string ForceLogout = "forceLogout";
}

// Payloads are intentionally tiny and non-sensitive. Real data is always re-fetched through the authorized REST API.

public sealed record PermissionsChangedMessage(string Reason, DateTime OccurredAt);

public sealed record EntityChangedMessage(string Entity, string Action, Guid? Id, DateTime OccurredAt);

public sealed record ForceLogoutMessage(string Reason, DateTime OccurredAt);
