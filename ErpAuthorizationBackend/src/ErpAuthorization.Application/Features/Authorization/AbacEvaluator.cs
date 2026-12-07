using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Application.Common.Security;
using ErpAuthorization.Domain.Authorization.Abac;

namespace ErpAuthorization.Application.Features.Authorization;

/// <summary>
/// Evaluates the ABAC policies of a permission for the current user.
/// </summary>
/// <remarks>
/// Rules:
/// <list type="bullet">
///   <item>No policy for the permission -> allowed (plain RBAC).</item>
///   <item>Any matching "Deny" policy -> denied (deny always wins).</item>
///   <item>Otherwise allowed only when at least one "Allow" policy matches.</item>
/// </list>
/// See docs/ABAC-DATASCOPE.md.
/// </remarks>
public sealed class AbacEvaluator(
    IAbacPolicyProvider policyProvider,
    ICurrentUser currentUser) : IAbacEvaluator
{
    private const string BranchIdClaim = "branch_id";
    private const string DepartmentIdClaim = "department_id";

    public async Task<bool> IsAllowedAsync(Guid userId, string permissionKey, CancellationToken cancellationToken)
    {
        var policies = await policyProvider.GetPoliciesAsync(permissionKey, cancellationToken);

        if (policies.Count == 0)
        {
            return true;
        }

        var allowed = false;

        foreach (var policy in policies)
        {
            var matches = policy.Conditions.All(condition => IsSatisfied(condition, userId));

            if (!matches)
            {
                continue;
            }

            if (policy.IsDeny)
            {
                return false;
            }

            if (policy.IsAllow)
            {
                allowed = true;
            }
        }

        return allowed;
    }

    private bool IsSatisfied(AbacCondition condition, Guid userId)
    {
        var actualValue = ReadSubjectAttribute(condition.SubjectAttribute, userId);

        if (actualValue is null)
        {
            return false;
        }

        return condition.Operator switch
        {
            AbacOperator.EqualTo =>
                actualValue.Equals(condition.ExpectedValue, StringComparison.OrdinalIgnoreCase),

            AbacOperator.NotEqualTo =>
                !actualValue.Equals(condition.ExpectedValue, StringComparison.OrdinalIgnoreCase),

            AbacOperator.In =>
                SplitList(condition.ExpectedValue).Contains(actualValue, StringComparer.OrdinalIgnoreCase),

            _ => false,
        };
    }

    private string? ReadSubjectAttribute(string attribute, Guid userId)
    {
        return attribute switch
        {
            AbacSubjectAttribute.UserId => userId.ToString(),
            AbacSubjectAttribute.BranchId => currentUser.FindClaim(BranchIdClaim),
            AbacSubjectAttribute.DepartmentId => currentUser.FindClaim(DepartmentIdClaim),
            _ => null,
        };
    }

    private static string[] SplitList(string value) =>
        value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
