namespace ErpAuthorization.Domain.Authorization.Abac;

public static class AbacEffect
{
    public const string Allow = "Allow";
    public const string Deny = "Deny";
}

public static class AbacOperator
{
    public const string EqualTo = "Equals";
    public const string NotEqualTo = "NotEquals";
    public const string In = "In";
}

public static class AbacSubjectAttribute
{
    public const string UserId = "UserId";
    public const string BranchId = "BranchId";
    public const string DepartmentId = "DepartmentId";
}
