using TaskTracker.Application.Common;

namespace TaskTracker.Application.Auth;

public interface IAuthService
{
    Task<Result<UserResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task<Result<TokenResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<Result<UserResponse>> GetUserAsync(Guid userId, CancellationToken cancellationToken);
}
