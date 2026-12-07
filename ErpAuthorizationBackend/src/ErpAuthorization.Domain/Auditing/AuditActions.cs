namespace ErpAuthorization.Domain.Auditing;

/// <summary>
/// Values written to AuthorizationAuditLogs.Action.
/// </summary>
public static class AuditActions
{
    public const string LoginSucceeded = "Auth.LoginSucceeded";
    public const string LoginFailed = "Auth.LoginFailed";
    public const string Logout = "Auth.Logout";

    public const string RoleCreated = "Role.Created";
    public const string RoleUpdated = "Role.Updated";

    public const string RoleGroupCreated = "RoleGroup.Created";
    public const string RoleGroupUpdated = "RoleGroup.Updated";

    public const string UserAuthorizationAssigned = "UserAuthorization.Assigned";
    public const string UserAuthorizationRemoved = "UserAuthorization.Removed";

    public const string UserCreated = "User.Created";
    public const string UserActivated = "User.Activated";
    public const string UserDeactivated = "User.Deactivated";
    public const string UserPasswordReset = "User.PasswordReset";
    public const string UserDeleted = "User.Deleted";
}
