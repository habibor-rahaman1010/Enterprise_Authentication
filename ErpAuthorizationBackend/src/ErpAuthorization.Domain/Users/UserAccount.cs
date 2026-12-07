namespace ErpAuthorization.Domain.Users;

/// <summary>
/// A user that can sign in to the system.
/// </summary>
/// <param name="Id">Primary key.</param>
/// <param name="UserName">Unique login name.</param>
/// <param name="PasswordHash">ASP.NET Core Identity password hash (never the plain password).</param>
/// <param name="IsActive">Inactive users cannot sign in and have no permissions.</param>
/// <param name="SecurityVersion">Incremented on every security-relevant change (used by the "Strict" cache mode).</param>
public sealed record UserAccount(
    Guid Id,
    string UserName,
    string PasswordHash,
    bool IsActive,
    long SecurityVersion);
