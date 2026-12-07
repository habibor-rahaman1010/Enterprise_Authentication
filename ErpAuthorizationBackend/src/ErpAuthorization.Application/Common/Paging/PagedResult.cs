namespace ErpAuthorization.Application.Common.Paging;

/// <summary>
/// One page of a server-side paginated list.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageNumber,
    int PageSize,
    long TotalCount,
    int TotalPages)
{
    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;

    public static PagedResult<T> Create(IReadOnlyList<T> items, PageRequest request, long totalCount)
    {
        var pageSize = request.SafePageSize;
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResult<T>(items, request.SafePageNumber, pageSize, totalCount, totalPages);
    }
}
