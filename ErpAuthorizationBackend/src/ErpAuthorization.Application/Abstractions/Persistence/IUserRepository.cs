using ErpAuthorization.Application.Common.Paging;
using ErpAuthorization.Application.Features.Users;
using ErpAuthorization.Domain.Users;

namespace ErpAuthorization.Application.Abstractions.Persistence;

/// <summary>
/// User accounts and their lifecycle. Every change is audited in the same SQL transaction.
/// </summary>
public interface IUserRepository
{
    Task<UserAccount?> FindByUserNameAsync(string userName, CancellationToken cancellationToken);

    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> IsActiveAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<UserListItem>> GetPagedAsync(PagedQuery query, CancellationToken cancellationToken);

    /// <exception cref="Common.Exceptions.ConflictException">The user name is taken.</exception>
    /// <exception cref="Common.Exceptions.ValidationException">The role / role group is missing or inactive.</exception>
    Task CreateAsync(NewUser user, Guid? actorId, CancellationToken cancellationToken);

    /// <returns>False when the user does not exist.</returns>
    Task<bool> SetActiveAsync(Guid id, bool isActive, Guid? actorId, CancellationToken cancellationToken);

    /// <returns>False when the user does not exist.</returns>
    Task<bool> ResetPasswordAsync(
        Guid id,
        string passwordHash,
        bool forceLogout,
        Guid? actorId,
        CancellationToken cancellationToken);

    /// <returns>False when the user does not exist.</returns>
    /// <exception cref="Common.Exceptions.ConflictException">Other records still reference the user.</exception>
    Task<bool> DeleteAsync(Guid id, Guid? actorId, CancellationToken cancellationToken);
}
