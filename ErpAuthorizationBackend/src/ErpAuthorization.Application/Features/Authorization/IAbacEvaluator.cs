namespace ErpAuthorization.Application.Features.Authorization;

/// <summary>
/// Attribute-based access control on top of the role permissions.
/// </summary>
public interface IAbacEvaluator
{
    Task<bool> IsAllowedAsync(Guid userId, string permissionKey, CancellationToken cancellationToken);
}
