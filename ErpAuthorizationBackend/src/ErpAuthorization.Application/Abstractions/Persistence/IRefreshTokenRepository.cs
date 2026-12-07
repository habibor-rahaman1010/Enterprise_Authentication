using ErpAuthorization.Domain.Authentication;

namespace ErpAuthorization.Application.Abstractions.Persistence;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task AddAsync(RefreshToken token, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically revokes <paramref name="current"/> and stores <paramref name="replacement"/>.
    /// </summary>
    /// <returns>False when the current token was already revoked or expired (a concurrent refresh won).</returns>
    Task<bool> RotateAsync(RefreshToken current, RefreshToken replacement, CancellationToken cancellationToken);

    Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken);
}
