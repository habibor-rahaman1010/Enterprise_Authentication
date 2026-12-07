using ErpAuthorization.Application.Abstractions.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace ErpAuthorization.Api.Realtime;

/// <summary>
/// Pushes realtime notifications through SignalR.
/// </summary>
/// <remarks>
/// Exceptions are NOT swallowed: this is only called by the outbox worker, which retries with back-off and
/// eventually parks the event as a dead letter. Security is unaffected either way, because the server
/// re-checks permissions on every request.
/// </remarks>
public sealed class SignalRAuthorizationNotifier(IHubContext<AuthorizationHub> hub) : IAuthorizationNotifier
{
    public Task UserPermissionsChangedAsync(Guid userId, string reason, CancellationToken cancellationToken = default)
    {
        var message = new PermissionsChangedMessage(reason, DateTime.UtcNow);

        return hub.Clients
            .Group(HubGroups.User(userId))
            .SendAsync(HubEvents.PermissionsChanged, message, cancellationToken);
    }

    public Task ForceLogoutAsync(Guid userId, string reason, CancellationToken cancellationToken = default)
    {
        var message = new ForceLogoutMessage(reason, DateTime.UtcNow);

        return hub.Clients
            .Group(HubGroups.User(userId))
            .SendAsync(HubEvents.ForceLogout, message, cancellationToken);
    }

    public Task EntityChangedAsync(string entity, string action, Guid? id, CancellationToken cancellationToken = default)
    {
        var message = new EntityChangedMessage(entity, action, id, DateTime.UtcNow);

        return hub.Clients
            .Group(HubGroups.AuthorizationAdmins)
            .SendAsync(HubEvents.EntityChanged, message, cancellationToken);
    }
}
