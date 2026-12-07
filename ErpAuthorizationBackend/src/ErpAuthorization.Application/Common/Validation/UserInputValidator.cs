using System.Text.RegularExpressions;

namespace ErpAuthorization.Application.Common.Validation;

/// <summary>
/// User name and password rules. The Angular client applies the same rules
/// (src/app/shared/validators/password.validators.ts).
/// </summary>
public static partial class UserInputValidator
{
    private const int UserNameMinLength = 3;
    private const int UserNameMaxLength = 150;
    private const int PasswordMinLength = 8;
    private const int PasswordMaxLength = 128;

    [GeneratedRegex(@"^[A-Za-z0-9_.@-]+$")]
    private static partial Regex UserNamePattern();

    /// <returns>An error message, or null when the value is valid.</returns>
    public static string? ValidateUserName(string? value)
    {
        var userName = value?.Trim();

        if (string.IsNullOrEmpty(userName))
        {
            return "User name is required.";
        }

        if (userName.Length < UserNameMinLength || userName.Length > UserNameMaxLength)
        {
            return $"User name must be between {UserNameMinLength} and {UserNameMaxLength} characters.";
        }

        if (!UserNamePattern().IsMatch(userName))
        {
            return "User name may contain only letters, digits and . _ @ -";
        }

        return null;
    }

    /// <returns>An error message, or null when the value is valid.</returns>
    public static string? ValidatePassword(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length < PasswordMinLength)
        {
            return $"Password must be at least {PasswordMinLength} characters.";
        }

        if (value.Length > PasswordMaxLength)
        {
            return $"Password must be at most {PasswordMaxLength} characters.";
        }

        var hasUpper = value.Any(char.IsUpper);
        var hasLower = value.Any(char.IsLower);
        var hasDigit = value.Any(char.IsDigit);

        if (!hasUpper || !hasLower || !hasDigit)
        {
            return "Password must contain an uppercase letter, a lowercase letter and a digit.";
        }

        return null;
    }
}
