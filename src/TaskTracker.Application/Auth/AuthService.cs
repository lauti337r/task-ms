using TaskTracker.Application.Common;
using TaskTracker.Domain.Users;

namespace TaskTracker.Application.Auth;

public sealed class AuthService(IUserRepository users, IPasswordHasher hasher, ITokenService tokens, TimeProvider clock) : IAuthService
{
    // Verified against when the email is unknown, so that path costs as much
    // as a wrong password and timing does not reveal registered emails.
    private readonly Lazy<string> _dummyHash = new(() => hasher.Hash(Guid.NewGuid().ToString()));

    public async Task<Result<UserResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors()
            .Add("email", UserRules.CheckEmail(request.Email))
            .Add("password", UserRules.CheckPassword(request.Password));
        if (errors.Any)
        {
            return Result<UserResponse>.Invalid(errors.ToDictionary());
        }

        var now = clock.GetUtcNow();
        var user = new User(Guid.CreateVersion7(now), UserRules.NormalizeEmail(request.Email!), hasher.Hash(request.Password!), now);

        // The unique index on lower(email) is the source of truth, so there is
        // no "check then insert" race: the repository reports the duplicate.
        return await users.AddAsync(user, cancellationToken)
            ? Result<UserResponse>.Success(ToResponse(user))
            : Result<UserResponse>.Conflict("email", "Email is already registered.");
    }

    public async Task<Result<TokenResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return Result<TokenResponse>.Unauthorized();
        }

        var user = await users.GetByEmailAsync(UserRules.NormalizeEmail(request.Email), cancellationToken);

        // Same answer, and the same work, for "no such user" and "wrong password".
        var passwordOk = hasher.Verify(request.Password, user?.PasswordHash ?? _dummyHash.Value);
        return user is not null && passwordOk
            ? Result<TokenResponse>.Success(tokens.CreateToken(user))
            : Result<TokenResponse>.Unauthorized();
    }

    public async Task<Result<UserResponse>> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken);
        return user is null
            ? Result<UserResponse>.NotFound()
            : Result<UserResponse>.Success(ToResponse(user));
    }

    private static UserResponse ToResponse(User user) => new(user.Id, user.Email, user.CreatedAt);
}
