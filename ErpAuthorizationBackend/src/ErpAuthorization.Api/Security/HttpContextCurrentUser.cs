using System.Security.Claims;
using ErpAuthorization.Application.Common.Security;

namespace ErpAuthorization.Api.Security;

/// <summary>
/// <see cref="ICurrentUser"/> backed by the user of the current HTTP request.
/// </summary>
public sealed class HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public Guid? UserId => Principal.GetUserId();

    public string? FindClaim(string claimType) => Principal?.FindFirstValue(claimType);
}
