using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Application.Abstractions.Realtime;
using ErpAuthorization.Application.Abstractions.Security;
using ErpAuthorization.Application.Common.Exceptions;
using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Common.Security;
using ErpAuthorization.Application.Common.Validation;
using ErpAuthorization.Domain.Authorization;

namespace ErpAuthorization.Application.Features.Users;

public interface IUserManagementService
{
    Task<PagedResult<UserListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken);

    /// <returns>The id of the new user.</returns>
    Task<Guid> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken);

    /// <summary>Activates or deactivates a user.</summary>
    Task UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken);

    Task ResetPasswordAsync(Guid id, ResetPasswordRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

/// <summary>
/// User lifecycle: create, activate / deactivate, reset password, delete.
/// </summary>
public sealed class UserManagementService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IUserPermissionCache permissionCache,
    ICurrentUser currentUser,
    IOutboxSignal outboxSignal) : IUserManagementService
{
    public Task<PagedResult<UserListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        return users.GetPagedAsync(query, cancellationToken);
    }

    public async Task<Guid> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var userName = request.UserName?.Trim() ?? string.Empty;

        var validationError =
            UserInputValidator.ValidateUserName(userName) ??
            UserInputValidator.ValidatePassword(request.Password);

        if (validationError is not null)
        {
            throw new ValidationException(validationError);
        }

        var grantsInitialAccess = request.RoleId is not null || request.RoleGroupId is not null;

        // Creating a user WITH access also needs the assignment permission.
        // Otherwise "User.Create" alone would be a privilege-escalation path.
        if (grantsInitialAccess)
        {
            await EnsureCurrentUserCanAssignAccessAsync(cancellationToken);
        }

        if (request.RoleId is not null && request.RoleGroupId is not null)
        {
            throw new ValidationException("Provide either RoleId or RoleGroupId, not both.");
        }

        var newUser = new NewUser(
            Id: Guid.NewGuid(),
            UserName: userName,
            PasswordHash: passwordHasher.Hash(request.Password),
            RoleId: request.RoleId,
            RoleGroupId: request.RoleGroupId);

        await users.CreateAsync(newUser, currentUser.UserId, cancellationToken);

        outboxSignal.Notify();
        return newUser.Id;
    }

    public async Task UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        if (!request.IsActive && id == currentUser.UserId)
        {
            throw new ValidationException("You cannot deactivate your own account.");
        }

        var found = await users.SetActiveAsync(id, request.IsActive, currentUser.UserId, cancellationToken);

        if (!found)
        {
            throw new NotFoundException("User not found.");
        }

        outboxSignal.Notify();
    }

    public async Task ResetPasswordAsync(Guid id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var validationError = UserInputValidator.ValidatePassword(request.NewPassword);

        if (validationError is not null)
        {
            throw new ValidationException(validationError);
        }

        var passwordHash = passwordHasher.Hash(request.NewPassword);

        // Resetting your own password must not kick you out of the tab you are using.
        var forceLogout = id != currentUser.UserId;

        var found = await users.ResetPasswordAsync(
            id,
            passwordHash,
            forceLogout,
            currentUser.UserId,
            cancellationToken);

        if (!found)
        {
            throw new NotFoundException("User not found.");
        }

        outboxSignal.Notify();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == currentUser.UserId)
        {
            throw new ValidationException("You cannot delete your own account.");
        }

        var found = await users.DeleteAsync(id, currentUser.UserId, cancellationToken);

        if (!found)
        {
            throw new NotFoundException("User not found.");
        }

        outboxSignal.Notify();
    }

    private async Task EnsureCurrentUserCanAssignAccessAsync(CancellationToken cancellationToken)
    {
        var actorId = currentUser.UserId;

        var snapshot = actorId is Guid id
            ? await permissionCache.GetAsync(id, cancellationToken)
            : null;

        if (snapshot is null || !snapshot.Permissions.Contains(PermissionKeys.UserAssignmentManage))
        {
            throw new ForbiddenException("You need the user assignment permission to give a new user access.");
        }
    }
}
