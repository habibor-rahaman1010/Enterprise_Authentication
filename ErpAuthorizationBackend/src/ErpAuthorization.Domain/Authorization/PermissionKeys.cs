namespace ErpAuthorization.Domain.Authorization;

/// <summary>
/// Permission keys seeded by Database/002_Seed.sql.
/// Keep in sync with the Angular client (src/app/core/auth/permissions.ts).
/// </summary>
public static class PermissionKeys
{
    /// <summary>Every permission of the authorization module starts with this prefix.</summary>
    public const string AuthorizationModulePrefix = "Authorization.";

    public const string PermissionList = "Authorization.Permission.List";

    public const string RoleList = "Authorization.Role.List";
    public const string RoleCreate = "Authorization.Role.Create";
    public const string RoleUpdate = "Authorization.Role.Update";

    public const string RoleGroupList = "Authorization.RoleGroup.List";
    public const string RoleGroupCreate = "Authorization.RoleGroup.Create";
    public const string RoleGroupUpdate = "Authorization.RoleGroup.Update";

    public const string UserAssignmentManage = "Authorization.UserAssignment.Manage";

    public const string UserCreate = "Authorization.User.Create";
    public const string UserUpdate = "Authorization.User.Update";
    public const string UserDelete = "Authorization.User.Delete";
    public const string UserResetPassword = "Authorization.User.ResetPassword";

    public const string AuditLogList = "Authorization.AuditLog.List";

    public const string ProformaInvoiceUpdate = "Sales.ProformaInvoice.Update";
}
