using TaskTracker.Domain.Users;

namespace TaskTracker.Application.Auth;

public interface ITokenService
{
    TokenResponse CreateToken(User user);
}
