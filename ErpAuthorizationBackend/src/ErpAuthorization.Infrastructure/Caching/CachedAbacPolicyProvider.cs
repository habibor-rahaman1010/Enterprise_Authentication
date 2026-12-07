using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Domain.Authorization.Abac;
using ErpAuthorization.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ErpAuthorization.Infrastructure.Caching;

/// <summary>
/// ABAC policies change rarely (admin / SQL only), so they are cached in memory - including the
/// common "no policy" answer. Most requests therefore need no query at all.
/// </summary>
internal sealed class CachedAbacPolicyProvider(
    AbacPolicyRepository repository,
    IMemoryCache memoryCache,
    IOptions<PermissionCacheOptions> options) : IAbacPolicyProvider
{
    public async Task<IReadOnlyList<AbacPolicy>> GetPoliciesAsync(
        string permissionKey,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"abac:{permissionKey.ToLowerInvariant()}";
        var timeToLive = TimeSpan.FromSeconds(options.Value.AbacSeconds);

        var policies = await memoryCache.GetOrCreateAsync(cacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = timeToLive;

            // Not tied to the request: a cancelled request must not leave a failed entry for everyone else.
            return repository.GetActivePoliciesAsync(permissionKey, CancellationToken.None);
        });

        return policies ?? [];
    }
}
