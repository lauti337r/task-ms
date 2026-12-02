using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Auth;
using TaskTracker.Infrastructure.Hosting;

namespace TaskTracker.Auth.Api.Controllers;

#pragma warning disable CS9113 // Stub: parameters are used once implemented.
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService auth) : ResultControllerBase
{
    [HttpPost("register")]
    public Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken cancellationToken) => throw new NotImplementedException();

    [HttpPost("login")]
    public Task<ActionResult<TokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken) => throw new NotImplementedException();

    [Authorize]
    [HttpGet("me")]
    public Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken) => throw new NotImplementedException();

    [AllowAnonymous]
    [HttpGet("public")]
    public ActionResult<PublicInfoResponse> Public() => throw new NotImplementedException();
}

public sealed record PublicInfoResponse(string Message);
