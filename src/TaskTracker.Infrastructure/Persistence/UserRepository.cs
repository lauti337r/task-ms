using Npgsql;
using TaskTracker.Application.Auth;
using TaskTracker.Domain.Users;

namespace TaskTracker.Infrastructure.Persistence;

#pragma warning disable CS9113 // Stub: parameters are used once implemented.
public sealed class UserRepository(NpgsqlDataSource dataSource) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<bool> AddAsync(User user, CancellationToken cancellationToken) => throw new NotImplementedException();
}
