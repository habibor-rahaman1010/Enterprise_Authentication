using ErpAuthorization.Domain.Authorization.Abac;

namespace ErpAuthorization.Application.Abstractions.Caching;

/// <summary>
/// Supplies the active ABAC policies of a permission. Implementations are expected to cache,
/// because this is called for every permission-protected request.
/// </summary>
public interface IAbacPolicyProvider
{
    Task<IReadOnlyList<AbacPolicy>> GetPoliciesAsync(string permissionKey, CancellationToken cancellationToken);
}
