using TaskTracker.Domain.Users;

namespace TaskTracker.Application.Auth;

public interface IUserRepository
{
    /// <param name="normalizedEmail">Trimmed, lowercase email.</param>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <returns>False when the email is already registered (unique index).</returns>
    Task<bool> AddAsync(User user, CancellationToken cancellationToken);
}
