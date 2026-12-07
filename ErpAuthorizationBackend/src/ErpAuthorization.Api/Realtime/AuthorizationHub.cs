using ErpAuthorization.Api.Security;
using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Domain.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ErpAuthorization.Api.Realtime;

/// <summary>
/// One-way "push" channel (server -> client). Client -> server methods are intentionally minimal.
/// </summary>
/// <remarks>
/// Every connection joins its private group "user:{id}". Users that hold any "Authorization.*" permission
/// also join "authorization-admins" to receive list-invalidation pings.
/// </remarks>
[Authorize]
public sealed class AuthorizationHub(IUserPermissionCache permissionCache, IUserRepository users) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User.GetUserId();

        if (userId is null || !await users.IsActiveAsync(userId.Value, Context.ConnectionAborted))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.User(userId.Value));
        await SyncAdminGroupAsync(userId.Value);

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Called by the client after every "permissionsChanged", so the admin-group membership follows the new permissions.
    /// </summary>
    public async Task SyncSubscriptions()
    {
        if (Context.User.GetUserId() is Guid userId)
        {
            await SyncAdminGroupAsync(userId);
        }
    }

    private async Task SyncAdminGroupAsync(Guid userId)
    {
        var snapshot = await permissionCache.GetAsync(userId, Context.ConnectionAborted);

        var isAdmin = snapshot is not null && snapshot.Permissions.Any(permission =>
            permission.StartsWith(PermissionKeys.AuthorizationModulePrefix, StringComparison.OrdinalIgnoreCase));

        if (isAdmin)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.AuthorizationAdmins);
        }
        else
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubGroups.AuthorizationAdmins);
        }
    }
}
