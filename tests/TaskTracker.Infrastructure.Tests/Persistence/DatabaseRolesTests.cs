using DotNet.Testcontainers.Builders;
using Npgsql;
using TaskTracker.Infrastructure.Persistence;
using TaskTracker.TestSupport;
using Testcontainers.PostgreSql;

namespace TaskTracker.Infrastructure.Tests.Persistence;

/// <summary>
/// Runs db/init/01-roles.sh exactly as docker-compose does (first start of an
/// empty volume) and checks the least-privilege split from DECISIONS.md D13.
/// </summary>
public sealed class DatabaseRolesTests : IAsyncLifetime
{
    private const string MigratorPassword = "migrator-test-pw";
    private const string AppPassword = "app-test-pw";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:19-alpine")
        .WithDatabase("tasktracker")
        .WithEnvironment("MIGRATOR_DB_PASSWORD", MigratorPassword)
        .WithEnvironment("APP_DB_PASSWORD", AppPassword)
        .WithResourceMapping(DirectoryPath.Of(Path.Combine(RepoPaths.Root, "db", "init")), DirectoryPath.Of("/docker-entrypoint-initdb.d/"))
        .Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    private string As(string user, string password) =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Username = user, Password = password }.ConnectionString;

    private string Migrator => As("tasktracker_migrator", MigratorPassword);

    private string App => As("tasktracker_app", AppPassword);

    [Fact]
    public async Task Migrator_CanCreateTheSchema()
    {
        await using var connection = new NpgsqlConnection(Migrator);
        await connection.OpenAsync(Ct);

        var applied = await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), Ct);

        applied.Should().NotBeEmpty();
    }

    [Fact]
    public async Task App_CanReadAndWriteRows()
    {
        await MigrateAsync();
        await using var connection = new NpgsqlConnection(App);
        await connection.OpenAsync(Ct);

        await ExecuteAsync(connection, """
            INSERT INTO users (id, email, password_hash) VALUES ('00000000-0000-0000-0000-0000000000aa', 'app@example.com', 'h');
            UPDATE users SET password_hash = 'h2' WHERE email = 'app@example.com';
            DELETE FROM users WHERE email = 'app@example.com';
            """);
    }

    [Theory]
    [InlineData("CREATE TABLE sneaky (id int)")]
    [InlineData("DROP TABLE tasks")]
    [InlineData("ALTER TABLE users ADD COLUMN is_admin boolean")]
    [InlineData("TRUNCATE users")]
    public async Task App_CannotChangeTheSchemaOrTruncate(string sql)
    {
        await MigrateAsync();
        await using var connection = new NpgsqlConnection(App);
        await connection.OpenAsync(Ct);

        var act = () => ExecuteAsync(connection, sql);

        (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState
            .Should().BeOneOf(PostgresErrorCodes.InsufficientPrivilege, "42501");
    }

    private async Task MigrateAsync()
    {
        await using var connection = new NpgsqlConnection(Migrator);
        await connection.OpenAsync(Ct);
        await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), Ct);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }
}
