namespace ErpAuthorization.Application.Features.Roles;

// ---- Requests --------------------------------------------------------------------------------

public sealed record RolePermissionInput(Guid PermissionId, string DataScope);

public sealed record CreateRoleRequest(
    string RoleCode,
    string RoleName,
    string? Description,
    IReadOnlyList<RolePermissionInput>? Permissions);

public sealed record UpdateRoleRequest(
    string RoleName,
    string? Description,
    bool IsActive,
    IReadOnlyList<RolePermissionInput>? Permissions);

// ---- Responses -------------------------------------------------------------------------------

public sealed record RoleListItem(
    Guid Id,
    string RoleCode,
    string RoleName,
    string? Description,
    bool IsActive);

public sealed record RolePermissionDetail(Guid PermissionId, string PermissionKey, string DataScope);

public sealed record RoleDetail(
    Guid Id,
    string RoleCode,
    string RoleName,
    string? Description,
    bool IsActive,
    IReadOnlyList<RolePermissionDetail> Permissions);
