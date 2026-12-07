namespace ErpAuthorization.Domain.Authentication;

/// <summary>
/// A stored refresh token. Only the SHA-256 hash of the token is persisted, never the raw value.
/// </summary>
public sealed record RefreshToken(
    Guid Id,
    Guid UserId,
    string TokenHash,
    DateTime ExpiresAt,
    Guid? ReplacedByTokenId,
    DateTime? RevokedAt,
    string? CreatedByIp)
{
    public bool IsRevoked => RevokedAt is not null;

    public bool IsExpired(DateTime utcNow) => ExpiresAt <= utcNow;
}
