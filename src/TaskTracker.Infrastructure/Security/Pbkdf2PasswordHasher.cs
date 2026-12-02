using System.Globalization;
using System.Security.Cryptography;
using TaskTracker.Application.Auth;

namespace TaskTracker.Infrastructure.Security;

/// <summary>
/// PBKDF2-HMAC-SHA256 from the base class library (DECISIONS.md D16).
/// Stored format: <c>PBKDF2-SHA256$iterations$base64(salt)$base64(hash)</c>,
/// so the work factor can be raised later without breaking old hashes.
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    public const int Iterations = 600_000;
    private const string Algorithm = "PBKDF2-SHA256";
    private const int SaltSize = 16;
    private const int HashSize = 32;

    // Accept older (lower) work factors so raising Iterations keeps existing
    // users able to log in, but refuse absurd values that would be either
    // trivially weak or a CPU-exhaustion vector.
    private const int MinimumIterations = 100_000;
    private const int MaximumIterations = 10_000_000;

    // Built once per process, on the first unknown-email login.
    private static readonly Lazy<string> DummyHash = new(() => new Pbkdf2PasswordHasher().Hash(Guid.NewGuid().ToString()));

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return string.Join('$', Algorithm, Iterations.ToString(CultureInfo.InvariantCulture), Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    public bool Verify(string password, string? passwordHash)
    {
        if (passwordHash is null)
        {
            // No such user: derive against a fixed dummy so this costs what a wrong password costs.
            Verify(password, DummyHash.Value);
            return false;
        }

        var parts = passwordHash.Split('$');
        if (parts.Length != 4
            || parts[0] != Algorithm
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations)
            || iterations is < MinimumIterations or > MaximumIterations)
        {
            return false;
        }

        byte[] salt, expected;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expected = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        // Constant-time comparison so timing does not reveal how many bytes matched.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
