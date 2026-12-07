namespace ErpAuthorization.Infrastructure.Caching;

/// <summary>
/// Bound from the "Authorization:Cache" configuration section.
/// </summary>
public sealed class PermissionCacheOptions
{
    public const string SectionName = "Authorization:Cache";

    /// <summary>
    /// "Fast" (default): a permission check needs no database query.
    /// "Strict": one cheap query per request (IsActive + SecurityVersion) for zero staleness.
    /// </summary>
    public string Mode { get; set; } = "Fast";

    /// <summary>How long a snapshot lives in Redis (safety net only; changes invalidate it immediately).</summary>
    public int RedisMinutes { get; set; } = 10;

    /// <summary>How long a snapshot lives in the in-process memory cache.</summary>
    public int LocalSeconds { get; set; } = 10;

    /// <summary>How long ABAC policies are cached in memory.</summary>
    public int AbacSeconds { get; set; } = 60;

    public bool IsStrict => string.Equals(Mode, "Strict", StringComparison.OrdinalIgnoreCase);
}
