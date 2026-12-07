using Dapper;
using ErpAuthorization.Domain.Authorization.Abac;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

/// <summary>
/// Reads ABAC policies. Used only by <see cref="Caching.CachedAbacPolicyProvider"/>.
/// </summary>
internal sealed class AbacPolicyRepository(ISqlConnectionFactory connectionFactory)
{
    public async Task<IReadOnlyList<AbacPolicy>> GetActivePoliciesAsync(
        string permissionKey,
        CancellationToken cancellationToken)
    {
        const string policiesSql = """
            SELECT Id, Effect
            FROM dbo.AbacPolicies
            WHERE PermissionKey = @permissionKey AND IsActive = 1
            """;

        const string conditionsSql = """
            SELECT SubjectAttribute, [Operator] AS Operator, ExpectedValue
            FROM dbo.AbacPolicyConditions
            WHERE PolicyId = @policyId
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var policyHeaders = (await connection.QueryAsync<(Guid Id, string Effect)>(new CommandDefinition(
            policiesSql,
            new { permissionKey },
            cancellationToken: cancellationToken))).AsList();

        var policies = new List<AbacPolicy>(policyHeaders.Count);

        foreach (var header in policyHeaders)
        {
            var conditions = (await connection.QueryAsync<AbacCondition>(new CommandDefinition(
                conditionsSql,
                new { policyId = header.Id },
                cancellationToken: cancellationToken))).AsList();

            policies.Add(new AbacPolicy(header.Id, header.Effect, conditions));
        }

        return policies;
    }
}
