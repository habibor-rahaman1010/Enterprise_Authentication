namespace ErpAuthorization.Domain.Authorization.Abac;

/// <summary>
/// An attribute-based access control policy attached to one permission key.
/// The policy matches when ALL of its conditions are true.
/// </summary>
public sealed record AbacPolicy(Guid Id, string Effect, IReadOnlyList<AbacCondition> Conditions)
{
    public bool IsDeny => Effect.Equals(AbacEffect.Deny, StringComparison.OrdinalIgnoreCase);

    public bool IsAllow => Effect.Equals(AbacEffect.Allow, StringComparison.OrdinalIgnoreCase);
}
