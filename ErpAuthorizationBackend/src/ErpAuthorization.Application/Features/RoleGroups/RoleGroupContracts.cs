namespace ErpAuthorization.Application.Features.RoleGroups;

// ---- Requests --------------------------------------------------------------------------------

public sealed record CreateRoleGroupRequest(
    string GroupCode,
    string GroupName,
    IReadOnlyList<Guid>? RoleIds);

public sealed record UpdateRoleGroupRequest(
    string GroupName,
    bool IsActive,
    IReadOnlyList<Guid>? RoleIds);

// ---- Responses -------------------------------------------------------------------------------

public sealed record RoleGroupListItem(
    Guid Id,
    string GroupCode,
    string GroupName,
    bool IsActive);

public sealed record RoleGroupDetail(
    Guid Id,
    string GroupCode,
    string GroupName,
    bool IsActive,
    IReadOnlyList<Guid> RoleIds);
