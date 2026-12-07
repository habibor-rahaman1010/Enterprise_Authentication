namespace ErpAuthorization.Application.Common.Paging;

/// <summary>
/// Common paging + search parameters, bound from the query string.
/// The "Safe" values are clamped so a client can never request a huge page from SQL Server.
/// </summary>
public abstract class PageRequest
{
    public const int MaxPageSize = 100;
    private const int MaxPageNumber = 1_000_000;

    protected PageRequest(int defaultPageSize)
    {
        PageSize = defaultPageSize;
    }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; }

    public string? Search { get; set; }

    public int SafePageNumber => Math.Clamp(PageNumber, 1, MaxPageNumber);

    public int SafePageSize => Math.Clamp(PageSize, 1, MaxPageSize);

    public int Offset => (SafePageNumber - 1) * SafePageSize;

    public string? NormalizedSearch => string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
}

/// <summary>
/// Query used by every list endpoint (roles, role groups, users, permissions).
/// </summary>
public sealed class PagedQuery : PageRequest
{
    public PagedQuery()
        : base(defaultPageSize: 10)
    {
    }

    /// <summary>Optional status filter. Null means "all".</summary>
    public bool? IsActive { get; set; }
}
