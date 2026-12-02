using TaskTracker.Infrastructure.Security;

namespace TaskTracker.Infrastructure.Tests.Security;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_IsSelfDescribingAndDoesNotContainThePassword()
    {
        var hash = _hasher.Hash("Demo1234!");

        hash.Should().StartWith("PBKDF2-SHA256$600000$").And.NotContain("Demo1234!");
        hash.Split('$').Should().HaveCount(4);
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashes()
    {
        _hasher.Hash("Demo1234!").Should().NotBe(_hasher.Hash("Demo1234!"), "each hash uses a random salt");
    }

    [Fact]
    public void Verify_WithCorrectPassword_ReturnsTrue()
    {
        _hasher.Verify("Demo1234!", _hasher.Hash("Demo1234!")).Should().BeTrue();
    }

    [Fact]
    public void Verify_WithWrongPassword_ReturnsFalse()
    {
        _hasher.Verify("demo1234!", _hasher.Hash("Demo1234!")).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain-text")]
    [InlineData("PBKDF2-SHA256$abc$c2FsdA==$aGFzaA==")]
    [InlineData("PBKDF2-SHA256$600000$not base64$aGFzaA==")]
    [InlineData("BCRYPT$600000$c2FsdA==$aGFzaA==")]
    public void Verify_WithMalformedHash_ReturnsFalseInsteadOfThrowing(string storedHash)
    {
        _hasher.Verify("Demo1234!", storedHash).Should().BeFalse();
    }

    [Fact]
    public void Verify_WhenIterationCountTampered_ReturnsFalse()
    {
        var parts = _hasher.Hash("Demo1234!").Split('$');
        parts[1] = "1000";

        _hasher.Verify("Demo1234!", string.Join('$', parts)).Should().BeFalse();
    }
}
