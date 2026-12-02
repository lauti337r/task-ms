using System.Text.RegularExpressions;

namespace TaskTracker.Domain.Users;

/// <summary>
/// Business rules for registration. Each Check method returns an error
/// message, or null when the value is valid.
/// </summary>
public static partial class UserRules
{
    public const int EmailMaxLength = 254;
    public const int PasswordMinLength = 8;

    public static string? CheckEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return "Email is required.";
        }

        var trimmed = email.Trim();
        if (trimmed.Length > EmailMaxLength)
        {
            return $"Email must be at most {EmailMaxLength} characters.";
        }

        return EmailFormat().IsMatch(trimmed) ? null : "Email is not a valid address.";
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static string? CheckPassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return "Password is required.";
        }

        // Spaces are allowed (passphrases) but don't count towards the minimum.
        if (password.Count(c => !char.IsWhiteSpace(c)) < PasswordMinLength)
        {
            return $"Password must be at least {PasswordMinLength} characters, not counting spaces.";
        }

        if (!password.Any(char.IsLetter))
        {
            return "Password must contain at least one letter.";
        }

        return password.Any(char.IsDigit) ? null : "Password must contain at least one digit.";
    }

    // Pragmatic, not RFC 5322: something@something.tld with no spaces or extra @.
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailFormat();
}
