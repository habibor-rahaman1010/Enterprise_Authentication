using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace ErpAuthorization.Infrastructure.Persistence;

internal interface ISqlConnectionFactory
{
    /// <summary>Opens a new connection. The caller owns (and must dispose) it.</summary>
    Task<DbConnection> OpenAsync(CancellationToken cancellationToken = default);
}

internal sealed class SqlConnectionFactory(IConfiguration configuration) : ISqlConnectionFactory
{
    public const string ConnectionStringName = "DefaultConnection";

    public async Task<DbConnection> OpenAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(configuration.GetConnectionString(ConnectionStringName));
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
