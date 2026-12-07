using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace ErpAuthorization.Api.Security.Permissions;

/// <summary>
/// Builds a policy for every "Permission:{key}" name, so permissions never have to be registered one by one.
/// Any other policy name falls back to the default provider.
/// </summary>
public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        var prefix = PermissionAuthorizeAttribute.PolicyPrefix;

        if (!policyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return base.GetPolicyAsync(policyName);
        }

        var permissionKey = policyName[prefix.Length..];

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(permissionKey))
            .Build();

        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}
