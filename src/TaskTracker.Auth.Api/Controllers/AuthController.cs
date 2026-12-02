using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Auth;
using TaskTracker.Infrastructure.Hosting;

namespace TaskTracker.Auth.Api.Controllers;

/// <summary>Registration, login (issues the JWT) and two endpoints to demo authorization.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService auth) : ResultControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.RegisterAsync(request, cancellationToken);
        return result.IsSuccess ? Created("/api/auth/me", result.Value) : Failure(result);
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.LoginAsync(request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Failure(result);
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
    {
        var result = await auth.GetUserAsync(User.GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Failure(result);
    }

    [AllowAnonymous]
    [HttpGet("public")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<PublicInfoResponse> Public() =>
        Ok(new PublicInfoResponse("This endpoint is public. Every other endpoint except register and login needs a Bearer token."));
}

public sealed record PublicInfoResponse(string Message);
