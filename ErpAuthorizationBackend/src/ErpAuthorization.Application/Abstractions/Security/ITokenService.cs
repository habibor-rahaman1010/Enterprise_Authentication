using ErpAuthorization.Domain.Users;

namespace ErpAuthorization.Application.Abstractions.Security;

public interface ITokenService
{
    /// <summary>Creates a short-lived JWT access token and a new random refresh token.</summary>
    TokenPair CreateTokenPair(UserAccount user);

    /// <summary>SHA-256 hash of a refresh token. Only the hash is stored in the database.</summary>
    string HashRefreshToken(string refreshToken);
}

/// <summary>
/// A freshly issued access token + refresh token.
/// The refresh token is sent to the browser ONLY as an HttpOnly cookie.
/// </summary>
public sealed record TokenPair(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);
