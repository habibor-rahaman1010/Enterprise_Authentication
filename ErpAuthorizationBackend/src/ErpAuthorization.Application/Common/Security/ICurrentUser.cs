namespace ErpAuthorization.Application.Common.Security;

/// <summary>
/// The user who sent the current request. Implemented by the API layer on top of HttpContext.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Null when the request is anonymous or the token has no valid user id.</summary>
    Guid? UserId { get; }

    /// <summary>Reads a claim of the current user's token (e.g. "branch_id"). Null when missing.</summary>
    string? FindClaim(string claimType);
}
