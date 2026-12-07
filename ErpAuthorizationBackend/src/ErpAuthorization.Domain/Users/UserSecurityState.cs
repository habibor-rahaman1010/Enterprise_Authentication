namespace ErpAuthorization.Domain.Users;

/// <summary>
/// The minimal, cheap-to-read security state of a user.
/// </summary>
public sealed record UserSecurityState(bool IsActive, long SecurityVersion);
