using TaskTracker.Application.Common;

namespace TaskTracker.Application.Auth;

#pragma warning disable CS9113 // Stub: parameters are used once implemented.
public sealed class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenService tokens, TimeProvider clock) : IAuthService
{
    public Task<Result<UserResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<TokenResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<UserResponse>> GetUserAsync(Guid userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
