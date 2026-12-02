using TaskTracker.Domain.Users;

namespace TaskTracker.Domain.Tests;

public class UserRulesTests
{
    [Theory]
    [InlineData("demo@tasktracker.dev")]
    [InlineData("first.last+tag@sub.example.co")]
    public void CheckEmail_WithValidAddress_IsValid(string email)
    {
        UserRules.CheckEmail(email).Should().BeNull();
    }

    [Theory]
    [InlineData(null, "Email is required.")]
    [InlineData("", "Email is required.")]
    [InlineData("   ", "Email is required.")]
    [InlineData("no-at-sign", "Email is not a valid address.")]
    [InlineData("two@@example.com", "Email is not a valid address.")]
    [InlineData("missing-domain@", "Email is not a valid address.")]
    [InlineData("@missing-local.com", "Email is not a valid address.")]
    [InlineData("no-tld@example", "Email is not a valid address.")]
    [InlineData("has space@example.com", "Email is not a valid address.")]
    public void CheckEmail_WithInvalidAddress_ReturnsError(string? email, string expected)
    {
        UserRules.CheckEmail(email).Should().Be(expected);
    }

    [Fact]
    public void CheckEmail_LongerThan254Characters_ReturnsError()
    {
        var email = new string('a', 64) + "@" + new string('b', 186) + ".com"; // 255 chars

        UserRules.CheckEmail(email).Should().Be("Email must be at most 254 characters.");
    }

    [Fact]
    public void NormalizeEmail_TrimsAndLowercases()
    {
        UserRules.NormalizeEmail("  Demo@TaskTracker.DEV ").Should().Be("demo@tasktracker.dev");
    }

    [Theory]
    [InlineData("abcdefg1")]
    [InlineData("Demo1234!")]
    [InlineData("correct horse 1")]
    public void CheckPassword_WithLetterDigitAndEightChars_IsValid(string password)
    {
        UserRules.CheckPassword(password).Should().BeNull();
    }

    [Theory]
    [InlineData(null, "Password is required.")]
    [InlineData("", "Password is required.")]
    [InlineData("abc123", "Password must be at least 8 characters, not counting spaces.")]
    // Report B10: spaces made "        1a" long enough.
    [InlineData("        1a", "Password must be at least 8 characters, not counting spaces.")]
    [InlineData("a b c 1 2 3 4", "Password must be at least 8 characters, not counting spaces.")]
    [InlineData("abcdefgh", "Password must contain at least one digit.")]
    [InlineData("12345678", "Password must contain at least one letter.")]
    public void CheckPassword_WhenPolicyNotMet_ReturnsError(string? password, string expected)
    {
        UserRules.CheckPassword(password).Should().Be(expected);
    }
}
