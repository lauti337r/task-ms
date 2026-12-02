using Microsoft.Extensions.Options;
using TaskTracker.Application.Auth;
using TaskTracker.Domain.Users;

namespace TaskTracker.Infrastructure.Security;

#pragma warning disable CS9113 // Stub: parameters are used once implemented.
public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    public TokenResponse CreateToken(User user) => throw new NotImplementedException();
}
