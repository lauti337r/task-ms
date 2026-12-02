using Microsoft.IdentityModel.Tokens;

namespace TaskTracker.Infrastructure.Security;

/// <summary>Shared by auth-api (issues tokens) and tasks-api (validates them). Section "Jwt".</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "";

    public string Audience { get; set; } = "";

    /// <summary>HMAC-SHA256 secret, at least 32 bytes. Comes from the environment, never from committed config.</summary>
    public string SigningKey { get; set; } = "";

    public int LifetimeMinutes { get; set; } = 60;

    public TokenValidationParameters CreateValidationParameters() => throw new NotImplementedException();
}
