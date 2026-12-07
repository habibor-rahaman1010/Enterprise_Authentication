namespace ErpAuthorization.Domain.Authorization.Abac;

/// <summary>
/// One condition of an ABAC policy, e.g. <c>BranchId In "1,2,3"</c>.
/// </summary>
/// <param name="SubjectAttribute">See <see cref="AbacSubjectAttribute"/>.</param>
/// <param name="Operator">See <see cref="AbacOperator"/>.</param>
/// <param name="ExpectedValue">The value to compare with ("In" expects a comma separated list).</param>
public sealed record AbacCondition(string SubjectAttribute, string Operator, string ExpectedValue);
