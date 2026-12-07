namespace ErpAuthorization.Application.Features.UserAssignments;

/// <summary>
/// Exactly one of <see cref="RoleId"/> or <see cref="RoleGroupId"/> must be set.
/// </summary>
public sealed record AssignUserAuthorizationRequest(Guid? RoleId, Guid? RoleGroupId);

public sealed record UserAuthorizationAssignmentView(
    Guid UserId,
    Guid? RoleId,
    string? RoleCode,
    string? RoleName,
    Guid? RoleGroupId,
    string? GroupCode,
    string? GroupName,
    long AuthorizationVersion);
