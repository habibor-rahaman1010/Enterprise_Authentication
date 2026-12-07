namespace ErpAuthorization.Domain.Authorization;

/// <summary>
/// How much data a permission applies to. Ordered from the narrowest (Own) to the widest (All).
/// </summary>
public static class DataScope
{
    public const string Own = "Own";
    public const string Team = "Team";
    public const string Branch = "Branch";
    public const string Company = "Company";
    public const string All = "All";

    public static IReadOnlyList<string> Values { get; } = [Own, Team, Branch, Company, All];

    public static bool IsValid(string? value) =>
        value is not null && Values.Contains(value, StringComparer.OrdinalIgnoreCase);
}
