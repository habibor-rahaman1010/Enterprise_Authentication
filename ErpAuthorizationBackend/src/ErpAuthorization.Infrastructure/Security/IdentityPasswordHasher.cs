using Microsoft.AspNetCore.Identity;
using IPasswordHasher = ErpAuthorization.Application.Abstractions.Security.IPasswordHasher;

namespace ErpAuthorization.Infrastructure.Security;

/// <summary>
/// Uses the ASP.NET Core Identity password hasher (PBKDF2), so existing password hashes stay valid.
/// </summary>
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    /// <summary>The Identity hasher does not use the user object; any placeholder works.</summary>
    private static readonly object NoUser = new();

    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password)
    {
        return _hasher.HashPassword(NoUser, password);
    }

    public bool Verify(string passwordHash, string password)
    {
        var result = _hasher.VerifyHashedPassword(NoUser, passwordHash, password);

        // "SuccessRehashNeeded" is still a correct password.
        return result != PasswordVerificationResult.Failed;
    }
}
