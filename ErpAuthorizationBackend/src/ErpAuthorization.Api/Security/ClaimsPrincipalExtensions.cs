using System.Security.Claims;

namespace ErpAuthorization.Api.Security;

public static class ClaimsPrincipalExtensions
{
    private const string SubjectClaim = "sub";

    /// <summary>Reads the user id from the access token. Null when missing or not a GUID.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal? principal)
    {
        var rawValue =
            principal?.FindFirstValue(ClaimTypes.NameIdentifier) ??
            principal?.FindFirstValue(SubjectClaim);

        return Guid.TryParse(rawValue, out var userId) ? userId : null;
    }
}
