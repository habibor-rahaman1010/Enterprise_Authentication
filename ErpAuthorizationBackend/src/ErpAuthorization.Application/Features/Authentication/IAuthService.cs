using ErpAuthorization.Application.Abstractions.Security;

namespace ErpAuthorization.Application.Features.Authentication;

public interface IAuthService
{
    /// <returns>Null when the credentials are wrong or the user is inactive.</returns>
    Task<LoginResult?> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken);

    /// <summary>Creates a new, active user without any access.</summary>
    /// <returns>The id of the new user.</returns>
    /// <exception cref="Common.Exceptions.ValidationException">Invalid user name or weak password.</exception>
    /// <exception cref="Common.Exceptions.ConflictException">The user name is taken.</exception>
    Task<Guid> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    /// <summary>Exchanges a refresh token for a new token pair (the refresh token is rotated).</summary>
    /// <returns>Null when the token is unknown, expired, reused or the user is inactive.</returns>
    Task<TokenPair?> RefreshAsync(
        string refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken);

    /// <summary>Revokes every refresh token of the token's owner (signs out all devices).</summary>
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);

    /// <returns>Null when the user does not exist or is inactive.</returns>
    Task<CurrentUserResponse?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);
}
