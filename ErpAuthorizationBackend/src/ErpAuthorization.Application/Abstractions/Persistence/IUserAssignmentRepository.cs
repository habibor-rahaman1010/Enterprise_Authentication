using ErpAuthorization.Application.Features.UserAssignments;

namespace ErpAuthorization.Application.Abstractions.Persistence;

/// <summary>
/// Which role OR role group a user holds.
/// </summary>
public interface IUserAssignmentRepository
{
    Task<UserAuthorizationAssignmentView?> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Creates or replaces the user's assignment and invalidates the user's cached permissions.</summary>
    /// <exception cref="Common.Exceptions.ValidationException">The role / role group is missing or inactive.</exception>
    /// <exception cref="Common.Exceptions.NotFoundException">The user does not exist.</exception>
    Task AssignAsync(
        Guid userId,
        Guid? roleId,
        Guid? roleGroupId,
        Guid? actorId,
        CancellationToken cancellationToken);

    /// <returns>False when the user had no assignment.</returns>
    Task<bool> RemoveAsync(Guid userId, Guid? actorId, CancellationToken cancellationToken);
}
