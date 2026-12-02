using Npgsql;
using TaskTracker.Infrastructure.Persistence;
using TaskTracker.TestSupport;

namespace TaskTracker.Infrastructure.Tests.Persistence;

public class SchemaMigratorTests(PostgresContainerFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void EmbeddedMigrations_ContainsInitScriptFirst()
    {
        var scripts = EmbeddedMigrations.Load();

        scripts.Should().NotBeEmpty();
        scripts[0].Version.Should().Be("001_init");
        scripts.Select(s => s.Version).Should().BeInAscendingOrder(StringComparer.Ordinal);
    }

    [Fact]
    public async Task ApplyAsync_OnEmptyDatabase_CreatesTablesAndRecordsVersion()
    {
        await using var connection = await OpenFreshDatabaseAsync();

        var applied = await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), Ct);

        applied.Should().Equal(EmbeddedMigrations.Load().Select(s => s.Version));
        (await TablesAsync(connection)).Should().Contain(["users", "tasks", "schema_migrations"]);
        (await ScalarAsync<long>(connection, "SELECT count(*) FROM schema_migrations WHERE version = '001_init'")).Should().Be(1);
    }

    [Fact]
    public async Task Migrations_IndexTheTaskListQuery()
    {
        // GET /api/tasks filters by user_id and orders by due_date NULLS LAST, created_at.
        await using var connection = await OpenFreshDatabaseAsync();
        await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), Ct);

        var definition = await ScalarAsync<string>(connection, "SELECT indexdef FROM pg_indexes WHERE indexname = 'ix_tasks_user_due'");

        // ASC NULLS LAST is the B-tree default, so Postgres prints it without modifiers.
        definition.Should().Contain("(user_id, due_date, created_at)");
        (await ScalarAsync<long>(connection, "SELECT count(*) FROM pg_indexes WHERE indexname = 'ix_tasks_user_id'")).Should().Be(0, "the composite index covers user_id lookups");
    }

    [Fact]
    public async Task ApplyAsync_RunTwice_AppliesNothingTheSecondTime()
    {
        await using var connection = await OpenFreshDatabaseAsync();
        await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), Ct);

        var second = await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), Ct);

        second.Should().BeEmpty();
    }

    [Fact]
    public async Task ApplyAsync_WhenScriptFails_RollsItBackAndDoesNotRecordIt()
    {
        await using var connection = await OpenFreshDatabaseAsync();
        MigrationScript[] scripts =
        [
            new("001_ok", "CREATE TABLE fine (id int);"),
            new("002_broken", "CREATE TABLE half_done (id int); SELECT * FROM no_such_table;"),
        ];

        var act = () => SchemaMigrator.ApplyAsync(connection, scripts, Ct);

        await act.Should().ThrowAsync<PostgresException>();
        var tables = await TablesAsync(connection);
        tables.Should().Contain("fine").And.NotContain("half_done");
        (await ScalarAsync<long>(connection, "SELECT count(*) FROM schema_migrations WHERE version = '002_broken'")).Should().Be(0);
    }

    [Fact]
    public async Task Schema_RejectsUnknownStatus()
    {
        await using var connection = await OpenMigratedDatabaseAsync();
        await ExecuteAsync(connection, "INSERT INTO users (id, email, password_hash) VALUES ('00000000-0000-0000-0000-000000000001', 'a@b.co', 'h')");

        var act = () => ExecuteAsync(connection,
            "INSERT INTO tasks (id, user_id, title, status) VALUES (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', 't', 'Bogus')");

        (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(PostgresErrorCodes.CheckViolation);
    }

    [Fact]
    public async Task Schema_RejectsEmailThatDiffersOnlyByCase()
    {
        await using var connection = await OpenMigratedDatabaseAsync();
        await ExecuteAsync(connection, "INSERT INTO users (id, email, password_hash) VALUES (gen_random_uuid(), 'same@example.com', 'h')");

        var act = () => ExecuteAsync(connection, "INSERT INTO users (id, email, password_hash) VALUES (gen_random_uuid(), 'SAME@example.com', 'h')");

        (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
    }

    [Fact]
    public async Task Schema_DeletingUserCascadesToTheirTasks()
    {
        await using var connection = await OpenMigratedDatabaseAsync();
        await ExecuteAsync(connection, """
            INSERT INTO users (id, email, password_hash) VALUES ('00000000-0000-0000-0000-000000000002', 'c@d.co', 'h');
            INSERT INTO tasks (id, user_id, title) VALUES (gen_random_uuid(), '00000000-0000-0000-0000-000000000002', 't');
            DELETE FROM users WHERE id = '00000000-0000-0000-0000-000000000002';
            """);

        (await ScalarAsync<long>(connection, "SELECT count(*) FROM tasks")).Should().Be(0);
    }

    private async Task<NpgsqlConnection> OpenFreshDatabaseAsync()
    {
        var connection = new NpgsqlConnection(await postgres.CreateDatabaseAsync());
        await connection.OpenAsync(Ct);
        return connection;
    }

    private async Task<NpgsqlConnection> OpenMigratedDatabaseAsync()
    {
        var connection = await OpenFreshDatabaseAsync();
        await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), Ct);
        return connection;
    }

    private static async Task<List<string>> TablesAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand("SELECT table_name FROM information_schema.tables WHERE table_schema = 'public'", connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var names = new List<string>();
        while (await reader.ReadAsync(Ct))
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private static async Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(Ct))!;
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }
}
