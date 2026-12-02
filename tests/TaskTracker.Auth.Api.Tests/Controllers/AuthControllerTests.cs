using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using TaskTracker.Application.Auth;
using TaskTracker.Application.Common;
using TaskTracker.Auth.Api.Controllers;

namespace TaskTracker.Auth.Api.Tests.Controllers;

public class AuthControllerTests
{
    private static readonly Guid UserId = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly UserResponse Profile = new(UserId, "demo@tasktracker.dev", DateTimeOffset.UnixEpoch);

    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _controller = new AuthController(_auth)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", UserId.ToString())], "Test")),
                },
            },
        };
    }

    [Fact]
    public async Task Register_WhenCreated_Returns201PointingAtMe()
    {
        var request = new RegisterRequest { Email = "demo@tasktracker.dev", Password = "Demo1234!" };
        _auth.RegisterAsync(request, Ct).Returns(Result<UserResponse>.Success(Profile));

        var response = await _controller.Register(request, Ct);

        var created = response.Result.Should().BeOfType<CreatedResult>().Subject;
        created.Location.Should().Be("/api/auth/me");
        created.Value.Should().Be(Profile);
    }

    [Fact]
    public async Task Register_WhenInvalid_Returns400()
    {
        var request = new RegisterRequest { Email = "x", Password = "y" };
        _auth.RegisterAsync(request, Ct).Returns(Result<UserResponse>.Invalid(new Dictionary<string, string[]> { ["email"] = ["bad"] }));

        var response = await _controller.Register(request, Ct);

        StatusOf(response.Result).Should().Be(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task Register_WhenEmailTaken_Returns409()
    {
        var request = new RegisterRequest { Email = "demo@tasktracker.dev", Password = "Demo1234!" };
        _auth.RegisterAsync(request, Ct).Returns(Result<UserResponse>.Conflict("email", "taken"));

        var response = await _controller.Register(request, Ct);

        StatusOf(response.Result).Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkWithToken()
    {
        var request = new LoginRequest { Email = "demo@tasktracker.dev", Password = "Demo1234!" };
        var token = new TokenResponse("jwt", DateTimeOffset.UnixEpoch);
        _auth.LoginAsync(request, Ct).Returns(Result<TokenResponse>.Success(token));

        var response = await _controller.Login(request, Ct);

        response.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(token);
    }

    [Fact]
    public async Task Login_WithBadCredentials_Returns401()
    {
        var request = new LoginRequest { Email = "demo@tasktracker.dev", Password = "nope" };
        _auth.LoginAsync(request, Ct).Returns(Result<TokenResponse>.Unauthorized());

        var response = await _controller.Login(request, Ct);

        StatusOf(response.Result).Should().Be(StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Me_ReturnsProfileOfTheTokenSubject()
    {
        _auth.GetUserAsync(UserId, Ct).Returns(Result<UserResponse>.Success(Profile));

        var response = await _controller.Me(Ct);

        response.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(Profile);
    }

    [Fact]
    public async Task Me_WhenUserNoLongerExists_Returns404()
    {
        _auth.GetUserAsync(UserId, Ct).Returns(Result<UserResponse>.NotFound());

        var response = await _controller.Me(Ct);

        StatusOf(response.Result).Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void Public_ReturnsAMessage()
    {
        var response = _controller.Public();

        response.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeOfType<PublicInfoResponse>()
            .Which.Message.Should().NotBeNullOrWhiteSpace();
    }

    private static int? StatusOf(IActionResult? result) => result.Should().BeOfType<ObjectResult>().Subject.StatusCode;
}
