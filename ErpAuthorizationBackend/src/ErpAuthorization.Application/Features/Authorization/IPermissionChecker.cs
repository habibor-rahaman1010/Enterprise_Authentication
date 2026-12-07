namespace ErpAuthorization.Application.Features.Authorization;

/// <summary>
/// Answers "may this user use this permission right now?" (RBAC + ABAC).
/// </summary>
public interface IPermissionChecker
{
    Task<bool> HasPermissionAsync(Guid userId, string permissionKey, CancellationToken cancellationToken);
}
