namespace ErpAuthorization.Application.Features.Users;

// ---- Requests --------------------------------------------------------------------------------

/// <summary>
/// Creates a user. Optionally gives initial access through ONE role or ONE role group.
/// </summary>
public sealed record CreateUserRequest(
    string UserName,
    string Password,
    Guid? RoleId,
    Guid? RoleGroupId);

public sealed record UpdateUserRequest(bool IsActive);

public sealed record ResetPasswordRequest(string NewPassword);

/// <summary>
/// Data handed to the repository to insert a new user (password already hashed).
/// </summary>
public sealed record NewUser(
    Guid Id,
    string UserName,
    string PasswordHash,
    Guid? RoleId,
    Guid? RoleGroupId);

// ---- Responses -------------------------------------------------------------------------------

public sealed record UserListItem(
    Guid Id,
    string UserName,
    bool IsActive,
    Guid? RoleId,
    string? RoleName,
    Guid? RoleGroupId,
    string? RoleGroupName,
    DateTime CreatedAt);
