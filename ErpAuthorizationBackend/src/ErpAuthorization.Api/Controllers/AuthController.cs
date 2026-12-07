using ErpAuthorization.Api.Security;
using ErpAuthorization.Api.Security.Cookies;
using ErpAuthorization.Api.Security.Csrf;
using ErpAuthorization.Application.Features.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ErpAuthorization.Api.Controllers;

/// <summary>
/// Sign-in, token refresh and sign-out.
/// </summary>
/// <remarks>
/// The refresh token travels ONLY in an HttpOnly cookie (see <see cref="RefreshTokenCookie"/>).
/// CSRF protection: SameSite cookie + a mandatory custom header (see <see cref="RequireCsrfHeaderAttribute"/>).
/// </remarks>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService authService,
    RefreshTokenCookie refreshTokenCookie,
    IOptions<RegistrationSettings> registrationSettings) : ControllerBase
{
    private string? ClientIpAddress => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("login")]
    [RequireCsrfHeader]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, ClientIpAddress, cancellationToken);

        if (result is null)
        {
            return Unauthorized(new { message = "Invalid credentials or inactive user." });
        }

        var tokens = result.Tokens;
        refreshTokenCookie.Write(Response, tokens.RefreshToken, tokens.RefreshTokenExpiresAt);

        return Ok(new LoginResponse(result.UserId, tokens.AccessToken, tokens.AccessTokenExpiresAt));
    }

    /// <summary>
    /// Self-registration. The new user can sign in but has no permissions until an administrator assigns access.
    /// </summary>
    [HttpPost("register")]
    [RequireCsrfHeader]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (!registrationSettings.Value.Enabled)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Self-registration is disabled. Ask an administrator to create your account." });
        }

        var id = await authService.RegisterAsync(request, cancellationToken);

        return Created(
            $"api/authorization/users/{id}",
            new { id, message = "Registration successful. You can now sign in." });
    }

    [HttpPost("refresh")]
    [RequireCsrfHeader]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var refreshToken = refreshTokenCookie.Read(Request);

        if (refreshToken is null)
        {
            return Unauthorized(new { message = "No refresh token." });
        }

        var tokens = await authService.RefreshAsync(refreshToken, ClientIpAddress, cancellationToken);

        if (tokens is null)
        {
            refreshTokenCookie.Delete(Response);
            return Unauthorized(new { message = "Invalid, expired, or reused refresh token." });
        }

        refreshTokenCookie.Write(Response, tokens.RefreshToken, tokens.RefreshTokenExpiresAt);

        return Ok(new AccessTokenResponse(tokens.AccessToken, tokens.AccessTokenExpiresAt));
    }

    [HttpPost("logout")]
    [RequireCsrfHeader]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var refreshToken = refreshTokenCookie.Read(Request);

        if (refreshToken is not null)
        {
            await authService.LogoutAsync(refreshToken, cancellationToken);
        }

        refreshTokenCookie.Delete(Response);
        return NoContent();
    }

    /// <summary>
    /// The current user + effective permissions. The Angular app calls this at start-up and every time
    /// SignalR reports "permissionsChanged".
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not Guid userId)
        {
            return Unauthorized();
        }

        var currentUser = await authService.GetCurrentUserAsync(userId, cancellationToken);

        return currentUser is null ? Unauthorized() : Ok(currentUser);
    }
}
