using ErpAuthorization.Domain.Authorization;

namespace ErpAuthorization.Application.Abstractions.Caching;

/// <summary>
/// Cached permission snapshots, so a permission check normally needs no database query.
/// </summary>
public interface IUserPermissionCache
{
    Task<UserPermissionSnapshot?> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Drops the cached snapshot on every API server.</summary>
    Task RemoveAsync(Guid userId, CancellationToken cancellationToken);
}
