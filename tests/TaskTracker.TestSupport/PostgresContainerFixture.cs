using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace TaskTracker.TestSupport;

/// <summary>
/// One PostgreSQL container per test assembly (registered with
/// [assembly: AssemblyFixture]). Each test asks for its own empty database,
/// so tests never share state and can run in parallel.
/// </summary>
public sealed class PostgresContainerFixture : IAsyncLifetime
{
    // Same major version as docker-compose.yml.
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:19-alpine").Build();

    public string AdminConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Creates a fresh, empty database and returns its connection string.</summary>
    public async Task<string> CreateDatabaseAsync()
    {
        var name = "test_" + Guid.NewGuid().ToString("N");
        await using (var connection = new NpgsqlConnection(AdminConnectionString))
        {
            await connection.OpenAsync();
            // Identifiers cannot be parameters; the name is generated above, never user input.
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        return new NpgsqlConnectionStringBuilder(AdminConnectionString) { Database = name }.ConnectionString;
    }
}
