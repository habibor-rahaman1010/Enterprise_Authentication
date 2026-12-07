using System.Data.Common;
using Dapper;
using ErpAuthorization.Application.Common.Paging;
using Microsoft.Data.SqlClient;

namespace ErpAuthorization.Infrastructure.Persistence;

internal static class SqlExtensions
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;
    private const int ForeignKeyViolation = 547;

    /// <summary>
    /// Runs <paramref name="work"/> inside one SQL transaction.
    /// The transaction is committed when the work completes and rolled back when it throws
    /// (an uncommitted transaction is rolled back when it is disposed).
    /// </summary>
    public static async Task<T> ExecuteInTransactionAsync<T>(
        this ISqlConnectionFactory connectionFactory,
        Func<DbConnection, DbTransaction, Task<T>> work,
        CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var result = await work(connection, transaction);

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc cref="ExecuteInTransactionAsync{T}"/>
    public static Task ExecuteInTransactionAsync(
        this ISqlConnectionFactory connectionFactory,
        Func<DbConnection, DbTransaction, Task> work,
        CancellationToken cancellationToken)
    {
        return connectionFactory.ExecuteInTransactionAsync<bool>(
            async (connection, transaction) =>
            {
                await work(connection, transaction);
                return true;
            },
            cancellationToken);
    }

    /// <summary>
    /// Runs a batch that returns two result sets - first the total row count, then the rows of one page -
    /// and wraps them in a <see cref="PagedResult{T}"/>.
    /// </summary>
    public static async Task<PagedResult<T>> QueryPageAsync<T>(
        this DbConnection connection,
        string sql,
        object parameters,
        PageRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CommandDefinition(sql, parameters, cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);

        var totalCount = await results.ReadSingleAsync<long>();
        var items = (await results.ReadAsync<T>()).AsList();

        return PagedResult<T>.Create(items, request, totalCount);
    }

    /// <summary>
    /// Turns a search term into a LIKE pattern ("%term%") with the LIKE wildcards escaped.
    /// </summary>
    public static string? ToContainsPattern(string? search)
    {
        if (search is null)
        {
            return null;
        }

        var escaped = search
            .Replace("[", "[[]")
            .Replace("%", "[%]")
            .Replace("_", "[_]");

        return $"%{escaped}%";
    }

    public static bool IsUniqueKeyViolation(this SqlException exception) =>
        exception.Number is UniqueIndexViolation or UniqueConstraintViolation;

    public static bool IsForeignKeyViolation(this SqlException exception) =>
        exception.Number == ForeignKeyViolation;
}
