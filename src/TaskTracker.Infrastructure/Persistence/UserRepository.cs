using Npgsql;
using TaskTracker.Application.Auth;
using TaskTracker.Domain.Users;

namespace TaskTracker.Infrastructure.Persistence;

/// <summary>Users table access with hand-written, parameterised SQL.</summary>
public sealed class UserRepository(NpgsqlDataSource dataSource) : IUserRepository
{
    private const string SelectColumns = "SELECT id, email, password_hash, created_at FROM users";

    public async Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand($"{SelectColumns} WHERE lower(email) = lower(@email)");
        command.Parameters.AddWithValue("email", normalizedEmail);
        return await ReadSingleAsync(command, cancellationToken);
    }

    public async Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand($"{SelectColumns} WHERE id = @id");
        command.Parameters.AddWithValue("id", userId);
        return await ReadSingleAsync(command, cancellationToken);
    }

    public async Task<bool> AddAsync(User user, CancellationToken cancellationToken)
    {
        // ON CONFLICT DO NOTHING turns a duplicate email into "0 rows" instead of an exception.
        await using var command = dataSource.CreateCommand(
            """
            INSERT INTO users (id, email, password_hash, created_at)
            VALUES (@id, @email, @password_hash, @created_at)
            ON CONFLICT DO NOTHING
            """);
        command.Parameters.AddWithValue("id", user.Id);
        command.Parameters.AddWithValue("email", user.Email);
        command.Parameters.AddWithValue("password_hash", user.PasswordHash);
        command.Parameters.AddWithValue("created_at", user.CreatedAt);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static async Task<User?> ReadSingleAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new User(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetFieldValue<DateTimeOffset>(3));
    }
}
