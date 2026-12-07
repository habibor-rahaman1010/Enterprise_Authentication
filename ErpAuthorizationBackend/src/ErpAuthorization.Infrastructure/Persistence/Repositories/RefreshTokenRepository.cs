using System.Data.Common;
using Dapper;
using ErpAuthorization.Application.Abstractions.Persistence;
using ErpAuthorization.Domain.Authentication;

namespace ErpAuthorization.Infrastructure.Persistence.Repositories;

internal sealed class RefreshTokenRepository(ISqlConnectionFactory connectionFactory) : IRefreshTokenRepository
{
    private const string InsertSql = """
        INSERT dbo.RefreshTokens (Id, UserId, TokenHash, ExpiresAt, CreatedByIp)
        VALUES (@Id, @UserId, @TokenHash, @ExpiresAt, @CreatedByIp);
        """;

    public async Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT Id, UserId, TokenHash, ExpiresAt, ReplacedByTokenId, RevokedAt, CreatedByIp
            FROM dbo.RefreshTokens
            WHERE TokenHash = @tokenHash
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<RefreshToken>(
            new CommandDefinition(sql, new { tokenHash }, cancellationToken: cancellationToken));
    }

    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        await InsertAsync(connection, transaction: null, token, cancellationToken);
    }

    public Task<bool> RotateAsync(RefreshToken current, RefreshToken replacement, CancellationToken cancellationToken)
    {
        // Only a token that is still valid can be rotated. If two requests race with the same token,
        // exactly one of them updates the row; the other one gets "false".
        const string revokeSql = """
            UPDATE dbo.RefreshTokens
            SET RevokedAt = SYSUTCDATETIME(),
                ReplacedByTokenId = @ReplacementId
            WHERE Id = @CurrentId
              AND RevokedAt IS NULL
              AND ExpiresAt > SYSUTCDATETIME();
            """;

        return connectionFactory.ExecuteInTransactionAsync(
            async (connection, transaction) =>
            {
                var revokedRows = await connection.ExecuteAsync(new CommandDefinition(
                    revokeSql,
                    new { CurrentId = current.Id, ReplacementId = replacement.Id },
                    transaction,
                    cancellationToken: cancellationToken));

                if (revokedRows != 1)
                {
                    return false;
                }

                await InsertAsync(connection, transaction, replacement, cancellationToken);
                return true;
            },
            cancellationToken);
    }

    public async Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.RefreshTokens
            SET RevokedAt = SYSUTCDATETIME()
            WHERE UserId = @userId AND RevokedAt IS NULL;
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(sql, new { userId }, cancellationToken: cancellationToken));
    }

    private static Task InsertAsync(
        DbConnection connection,
        DbTransaction? transaction,
        RefreshToken token,
        CancellationToken cancellationToken)
    {
        return connection.ExecuteAsync(new CommandDefinition(InsertSql, token, transaction, cancellationToken: cancellationToken));
    }
}
