namespace ErpAuthorization.Application.Abstractions.Realtime;

/// <summary>
/// Pushes realtime notifications to connected browsers.
/// Payloads are tiny and non-sensitive: clients always re-fetch real data through the authorized REST API.
/// </summary>
public interface IAuthorizationNotifier
{
    /// <summary>Tells ONE user that their effective permissions changed.</summary>
    Task UserPermissionsChangedAsync(Guid userId, string reason, CancellationToken cancellationToken = default);

    /// <summary>Tells ONE user to sign out immediately (account disabled / deleted / password reset).</summary>
    Task ForceLogoutAsync(Guid userId, string reason, CancellationToken cancellationToken = default);

    /// <summary>Tells the authorization administrators that a list (roles, users, ...) changed.</summary>
    Task EntityChangedAsync(string entity, string action, Guid? id, CancellationToken cancellationToken = default);
}
