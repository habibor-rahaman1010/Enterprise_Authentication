namespace ErpAuthorization.Domain.Outbox;

/// <summary>
/// Values written to OutboxEvents.EventType.
/// </summary>
public static class OutboxEventTypes
{
    /// <summary>Drop the user's cached permissions and push "permissionsChanged" to the user.</summary>
    public const string UserPermissionInvalidation = "UserPermissionInvalidation";

    /// <summary>Push "forceLogout" to the user (account disabled / deleted / password reset).</summary>
    public const string ForceLogout = "ForceLogout";

    /// <summary>Push "entityChanged" to the authorization administrators so their lists reload.</summary>
    public const string EntityChanged = "EntityChanged";
}

/// <summary>
/// Reasons sent with a ForceLogout event. The Angular login page shows a message for each one.
/// </summary>
public static class ForceLogoutReasons
{
    public const string Disabled = "disabled";
    public const string Deleted = "deleted";
    public const string PasswordReset = "password-reset";
}
