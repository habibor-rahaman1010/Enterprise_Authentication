using Microsoft.Extensions.Options;

namespace ErpAuthorization.Api.Security.Cookies;

/// <summary>
/// Bound from the "Cookies" configuration section.
/// </summary>
public sealed class CookieSettings
{
    public const string SectionName = "Cookies";

    /// <summary>Must be true in production (HTTPS only).</summary>
    public bool Secure { get; set; } = true;

    /// <summary>"Lax" (default), "Strict" or "None".</summary>
    public string SameSite { get; set; } = "Lax";
}

/// <summary>
/// Reads and writes the refresh-token cookie.
/// </summary>
/// <remarks>
/// The refresh token lives ONLY in this HttpOnly cookie: JavaScript - and therefore XSS - can never read it.
/// The cookie path is limited to /api/auth, so it is not sent with ordinary API calls.
/// </remarks>
public sealed class RefreshTokenCookie(IOptions<CookieSettings> settings)
{
    public const string Name = "erp_rt";
    private const string CookiePath = "/api/auth";

    public string? Read(HttpRequest request)
    {
        var value = request.Cookies[Name];
        return string.IsNullOrEmpty(value) ? null : value;
    }

    public void Write(HttpResponse response, string refreshToken, DateTime expiresAtUtc)
    {
        response.Cookies.Append(Name, refreshToken, BuildOptions(expiresAtUtc));
    }

    public void Delete(HttpResponse response)
    {
        response.Cookies.Delete(Name, BuildOptions(expires: null));
    }

    private CookieOptions BuildOptions(DateTimeOffset? expires)
    {
        var sameSite = Enum.TryParse<SameSiteMode>(settings.Value.SameSite, ignoreCase: true, out var parsed)
            ? parsed
            : SameSiteMode.Lax;

        // Browsers only accept SameSite=None together with Secure.
        var secure = settings.Value.Secure || sameSite == SameSiteMode.None;

        return new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = sameSite,
            Path = CookiePath,
            IsEssential = true,
            Expires = expires,
        };
    }
}
