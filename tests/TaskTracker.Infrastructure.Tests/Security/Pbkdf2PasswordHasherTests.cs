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
    public void Verify_WithoutAStoredHash_ReturnsFalse()
    {
        // Login passes null for an unknown email; the hasher still does a full derivation.
        _hasher.Verify("Demo1234!", null).Should().BeFalse();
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
        parts[1] = "700000";

        _hasher.Verify("Demo1234!", string.Join('$', parts)).Should().BeFalse("the hash was derived with 600000 iterations");
    }

    [Fact]
    public void Verify_HashFromAnOlderWorkFactor_StillVerifies()
    {
        // Raising Iterations later must not lock out existing users.
        var salt = new byte[16];
        var hash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2("Demo1234!", salt, 310_000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
        var stored = $"PBKDF2-SHA256$310000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";

        _hasher.Verify("Demo1234!", stored).Should().BeTrue();
    }

    [Theory]
    [InlineData("1000")]
    [InlineData("2000000000")]
    public void Verify_WithImplausibleIterationCount_ReturnsFalseWithoutWork(string iterations)
    {
        var parts = _hasher.Hash("Demo1234!").Split('$');
        parts[1] = iterations;

        _hasher.Verify("Demo1234!", string.Join('$', parts)).Should().BeFalse();
    }
}
