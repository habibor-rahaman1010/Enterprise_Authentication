using ErpAuthorization.Application.Abstractions.Security;

namespace ErpAuthorization.Application.Features.Authentication;

public sealed record LoginRequest(string UserName, string Password);

/// <summary>
/// Self-registration. The new account starts WITHOUT any role; an administrator grants access later.
/// </summary>
public sealed record RegisterRequest(string UserName, string Password);

/// <summary>
/// The refresh token is NEVER part of a JSON body; it travels in an HttpOnly cookie.
/// </summary>
public sealed record LoginResponse(Guid UserId, string AccessToken, DateTime AccessTokenExpiresAt);

public sealed record AccessTokenResponse(string AccessToken, DateTime AccessTokenExpiresAt);

/// <summary>
/// The signed-in user and their effective permissions (GET /api/auth/me).
/// </summary>
public sealed record CurrentUserResponse(
    Guid UserId,
    string UserName,
    long Version,
    IReadOnlyList<string> Permissions,
    IReadOnlyDictionary<string, string> Scopes);

/// <summary>
/// Result of a successful login, used by the controller to build the response and the cookie.
/// </summary>
public sealed record LoginResult(Guid UserId, TokenPair Tokens);
