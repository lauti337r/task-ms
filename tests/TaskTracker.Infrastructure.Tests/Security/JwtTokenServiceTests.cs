using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using TaskTracker.Domain.Users;
using TaskTracker.Infrastructure.Security;

namespace TaskTracker.Infrastructure.Tests.Security;

public class JwtTokenServiceTests
{
    private static readonly User Demo = new(Guid.Parse("44444444-4444-4444-4444-444444444444"), "demo@tasktracker.dev", "h", DateTimeOffset.UnixEpoch);

    private static JwtOptions Options(string key = "test-signing-key-that-is-at-least-32-bytes-long") => new()
    {
        Issuer = "TaskTracker.Auth",
        Audience = "TaskTracker.Api",
        SigningKey = key,
        LifetimeMinutes = 60,
    };

    // Token validation uses the real clock, so issue tokens relative to it.
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static JwtTokenService Service(JwtOptions options, DateTimeOffset issuedAt) =>
        new(Microsoft.Extensions.Options.Options.Create(options), new FakeTimeProvider(issuedAt));

    [Fact]
    public void CreateToken_ExpiresAfterConfiguredLifetime()
    {
        var token = Service(Options(), Now).CreateToken(Demo);

        token.ExpiresAt.Should().Be(Now.AddMinutes(60));
    }

    [Fact]
    public async Task CreateToken_ProducesTokenThatValidatesWithSharedParameters()
    {
        var options = Options();
        var token = Service(options, Now).CreateToken(Demo);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, options.CreateValidationParameters());

        result.IsValid.Should().BeTrue();
        result.Claims["sub"].Should().Be(Demo.Id.ToString());
        result.Claims["email"].Should().Be(Demo.Email);
    }

    [Fact]
    public async Task Validation_RejectsTokenSignedWithAnotherKey()
    {
        var forged = Service(Options("another-key-that-is-also-at-least-32-bytes!!"), Now).CreateToken(Demo);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(forged.Token, Options().CreateValidationParameters());

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validation_RejectsExpiredToken()
    {
        var expired = Service(Options(), Now.AddHours(-2)).CreateToken(Demo);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(expired.Token, Options().CreateValidationParameters());

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validation_RejectsTokenForAnotherAudience()
    {
        var other = Options();
        other.Audience = "SomeOtherApi";
        var token = Service(other, Now).CreateToken(Demo);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Options().CreateValidationParameters());

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validation_RejectsTokenFromAnotherIssuer()
    {
        var other = Options();
        other.Issuer = "Mallory";
        var token = Service(other, Now).CreateToken(Demo);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, Options().CreateValidationParameters());

        result.IsValid.Should().BeFalse();
    }
}
