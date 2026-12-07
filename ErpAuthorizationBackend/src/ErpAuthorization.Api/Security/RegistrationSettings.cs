namespace ErpAuthorization.Api.Security;

/// <summary>
/// Bound from the "Registration" configuration section.
/// </summary>
public sealed class RegistrationSettings
{
    public const string SectionName = "Registration";

    /// <summary>
    /// When false, POST /api/auth/register is refused and only administrators can create users.
    /// </summary>
    public bool Enabled { get; set; } = true;
}
