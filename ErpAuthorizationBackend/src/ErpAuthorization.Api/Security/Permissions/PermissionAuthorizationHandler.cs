using ErpAuthorization.Application.Features.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace ErpAuthorization.Api.Security.Permissions;

/// <summary>
/// Connects ASP.NET Core authorization to the application's permission check.
/// </summary>
public sealed class PermissionAuthorizationHandler(IPermissionChecker permissionChecker)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.GetUserId() is not Guid userId)
        {
            return;
        }

        var allowed = await permissionChecker.HasPermissionAsync(
            userId,
            requirement.PermissionKey,
            CancellationToken.None);

        if (allowed)
        {
            context.Succeed(requirement);
        }
    }
}
