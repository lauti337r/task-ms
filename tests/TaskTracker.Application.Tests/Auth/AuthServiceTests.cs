using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TaskTracker.Application.Auth;
using TaskTracker.Application.Common;
using TaskTracker.Domain.Users;

namespace TaskTracker.Application.Tests.Auth;

public class AuthServiceTests
{
    private static readonly DateTimeOffset UtcNow = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _hasher.Hash(Arg.Any<string>()).Returns(ci => "hashed:" + ci.Arg<string>());
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string?>()).Returns(ci => ci.ArgAt<string?>(1) == "hashed:" + ci.ArgAt<string>(0));
        _users.AddAsync(Arg.Any<User>(), Ct).Returns(true);
        _service = new AuthService(_users, _hasher, _tokens, new FakeTimeProvider(UtcNow));
    }

    private static User ExistingUser() =>
        new(Guid.Parse("33333333-3333-3333-3333-333333333333"), "demo@tasktracker.dev", "hashed:Demo1234!", UtcNow.AddDays(-1));

    // ---- Register ----

    [Fact]
    public async Task RegisterAsync_WithValidRequest_StoresNormalisedEmailAndHashedPassword()
    {
        var result = await _service.RegisterAsync(new RegisterRequest { Email = "  New@Example.COM ", Password = "Secret123" }, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
        await _users.Received(1).AddAsync(
            Arg.Is<User>(u =>
                u.Email == "new@example.com" &&
                u.PasswordHash == "hashed:Secret123" &&
                u.CreatedAt == UtcNow &&
                u.Id != Guid.Empty),
            Ct);
        result.Value!.Email.Should().Be("new@example.com");
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidEmailAndWeakPassword_ReturnsBothErrors()
    {
        var result = await _service.RegisterAsync(new RegisterRequest { Email = "not-an-email", Password = "short" }, Ct);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.Errors.Should().ContainKeys("email", "password");
        await _users.DidNotReceiveWithAnyArgs().AddAsync(default!, Ct);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyTaken_ReturnsConflict()
    {
        _users.AddAsync(Arg.Any<User>(), Ct).Returns(false);

        var result = await _service.RegisterAsync(new RegisterRequest { Email = "demo@tasktracker.dev", Password = "Secret123" }, Ct);

        result.Status.Should().Be(ResultStatus.Conflict);
        result.Errors.Should().ContainKey("email");
    }

    // ---- Login ----

    [Fact]
    public async Task LoginAsync_WithCorrectCredentials_ReturnsToken()
    {
        var user = ExistingUser();
        var token = new TokenResponse("jwt", UtcNow.AddHours(1));
        _users.GetByEmailAsync("demo@tasktracker.dev", Ct).Returns(user);
        _tokens.CreateToken(user).Returns(token);

        var result = await _service.LoginAsync(new LoginRequest { Email = " DEMO@tasktracker.dev", Password = "Demo1234!" }, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
        result.Value.Should().Be(token);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsUnauthorized()
    {
        _users.GetByEmailAsync("demo@tasktracker.dev", Ct).Returns(ExistingUser());

        var result = await _service.LoginAsync(new LoginRequest { Email = "demo@tasktracker.dev", Password = "Wrong1234" }, Ct);

        result.Status.Should().Be(ResultStatus.Unauthorized);
        _tokens.DidNotReceiveWithAnyArgs().CreateToken(default!);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ReturnsUnauthorized()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Ct).Returns((User?)null);

        var result = await _service.LoginAsync(new LoginRequest { Email = "nobody@example.com", Password = "Demo1234!" }, Ct);

        result.Status.Should().Be(ResultStatus.Unauthorized);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_StillRunsAPasswordCheck()
    {
        // Otherwise the response time reveals whether the email is registered.
        _users.GetByEmailAsync(Arg.Any<string>(), Ct).Returns((User?)null);

        await _service.LoginAsync(new LoginRequest { Email = "nobody@example.com", Password = "Demo1234!" }, Ct);

        // A null hash tells the (singleton) hasher to burn the same work against
        // its own dummy hash; hashing here would make this path slower instead.
        _hasher.Received(1).Verify("Demo1234!", null);
        _hasher.DidNotReceiveWithAnyArgs().Hash(default!);
    }

    [Theory]
    [InlineData(null, "Demo1234!")]
    [InlineData("demo@tasktracker.dev", null)]
    public async Task LoginAsync_WithMissingField_ReturnsUnauthorized(string? email, string? password)
    {
        var result = await _service.LoginAsync(new LoginRequest { Email = email, Password = password }, Ct);

        result.Status.Should().Be(ResultStatus.Unauthorized);
    }

    // ---- Current user ----

    [Fact]
    public async Task GetUserAsync_WhenUserExists_ReturnsProfileWithoutHash()
    {
        var user = ExistingUser();
        _users.GetByIdAsync(user.Id, Ct).Returns(user);

        var result = await _service.GetUserAsync(user.Id, Ct);

        result.Value.Should().Be(new UserResponse(user.Id, user.Email, user.CreatedAt));
    }

    [Fact]
    public async Task GetUserAsync_WhenUserNoLongerExists_ReturnsNotFound()
    {
        _users.GetByIdAsync(Arg.Any<Guid>(), Ct).Returns((User?)null);

        var result = await _service.GetUserAsync(Guid.NewGuid(), Ct);

        result.Status.Should().Be(ResultStatus.NotFound);
    }
}
