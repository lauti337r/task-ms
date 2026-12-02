namespace TaskTracker.TestSupport;

/// <summary>Configuration the API factories inject, mirroring what docker-compose passes in.</summary>
public static class TestSettings
{
    public const string JwtIssuer = "TaskTracker.Auth";
    public const string JwtAudience = "TaskTracker.Api";
    public const string JwtSigningKey = "integration-test-signing-key-at-least-32-bytes";
    public const string AllowedOrigin = "http://allowed.test:3737";

    public static Dictionary<string, string?> For(string connectionString) => new()
    {
        ["ConnectionStrings:TaskTracker"] = connectionString,
        ["ConnectionStrings:TaskTrackerMigrations"] = connectionString,
        ["Jwt:Issuer"] = JwtIssuer,
        ["Jwt:Audience"] = JwtAudience,
        ["Jwt:SigningKey"] = JwtSigningKey,
        ["Cors:AllowedOrigins:0"] = AllowedOrigin,
    };
}
