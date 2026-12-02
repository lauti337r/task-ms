using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using TaskTracker.Domain.Tasks;
using TaskTracker.Infrastructure.Persistence;
using TaskTracker.Infrastructure.Security;
using TaskTracker.TestSupport;

namespace TaskTracker.Infrastructure.Tests.Persistence;

public class DatabaseInitializerTests(PostgresContainerFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset UtcNow = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 3, 10);
    private static readonly Pbkdf2PasswordHasher Hasher = new();

    private static DatabaseInitializer Initializer(string connectionString, bool seed) => new(
        new DatabaseOptions { AppConnectionString = connectionString, MigrationConnectionString = connectionString, SeedDemoData = seed },
        Hasher,
        new FakeTimeProvider(UtcNow),
        NullLogger<DatabaseInitializer>.Instance);

    [Fact]
    public async Task InitializeAsync_WithoutSeeding_MigratesButCreatesNoUsers()
    {
        var cs = await postgres.CreateDatabaseAsync();

        await Initializer(cs, seed: false).InitializeAsync(Ct);

        (await CountAsync(cs, "SELECT count(*) FROM schema_migrations")).Should().BeGreaterThan(0);
        (await CountAsync(cs, "SELECT count(*) FROM users")).Should().Be(0);
    }

    [Fact]
    public async Task InitializeAsync_WithSeeding_CreatesDemoUsersWithHashedPasswords()
    {
        var cs = await postgres.CreateDatabaseAsync();

        await Initializer(cs, seed: true).InitializeAsync(Ct);

        await using var db = NpgsqlDataSource.Create(cs);
        var users = new UserRepository(db);
        var demo = await users.GetByEmailAsync("demo@tasktracker.dev", Ct);
        var other = await users.GetByEmailAsync("other@tasktracker.dev", Ct);
        Hasher.Verify("Demo1234!", demo!.PasswordHash).Should().BeTrue();
        Hasher.Verify("Other1234!", other!.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task InitializeAsync_WithSeeding_GivesDemoAVariedTaskList()
    {
        var cs = await postgres.CreateDatabaseAsync();

        await Initializer(cs, seed: true).InitializeAsync(Ct);

        var (demoTasks, otherTasks) = await SeededTasksAsync(cs);
        demoTasks.Count.Should().BeInRange(6, 8);
        demoTasks.Select(t => t.Status).Should().Contain([TaskItemStatus.Todo, TaskItemStatus.InProgress, TaskItemStatus.Done]);
        demoTasks.Should().Contain(t => t.DueDate < Today && t.Status != TaskItemStatus.Done, "one task should be overdue");
        demoTasks.Should().Contain(t => t.DueDate == null);
        otherTasks.Count.Should().BeInRange(2, 3);
    }

    [Fact]
    public async Task InitializeAsync_RunTwice_DoesNotDuplicateOrResurrectData()
    {
        var cs = await postgres.CreateDatabaseAsync();
        await Initializer(cs, seed: true).InitializeAsync(Ct);
        await ExecuteAsync(cs, "DELETE FROM tasks WHERE id = (SELECT id FROM tasks LIMIT 1)");
        var before = await CountAsync(cs, "SELECT count(*) FROM tasks");

        await Initializer(cs, seed: true).InitializeAsync(Ct);

        (await CountAsync(cs, "SELECT count(*) FROM users")).Should().Be(2);
        (await CountAsync(cs, "SELECT count(*) FROM tasks")).Should().Be(before);
    }

    [Fact]
    public async Task InitializeAsync_ConcurrentStartups_DoNotRace()
    {
        var cs = await postgres.CreateDatabaseAsync();

        // Simulates tasks-api and auth-api starting at the same moment.
        await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Initializer(cs, seed: true).InitializeAsync(Ct)));

        (await CountAsync(cs, "SELECT count(*) FROM schema_migrations")).Should().Be(EmbeddedMigrations.Load().Count);
        (await CountAsync(cs, "SELECT count(*) FROM users")).Should().Be(2);
    }

    private static async Task<(List<TaskItem> Demo, List<TaskItem> Other)> SeededTasksAsync(string cs)
    {
        await using var db = NpgsqlDataSource.Create(cs);
        var users = new UserRepository(db);
        var tasks = new TaskRepository(db);
        var demo = await users.GetByEmailAsync("demo@tasktracker.dev", Ct);
        var other = await users.GetByEmailAsync("other@tasktracker.dev", Ct);
        return ([.. await tasks.ListAsync(demo!.Id, Ct)], [.. await tasks.ListAsync(other!.Id, Ct)]);
    }

    private static async Task<long> CountAsync(string cs, string sql)
    {
        await using var connection = new NpgsqlConnection(cs);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }

    private static async Task ExecuteAsync(string cs, string sql)
    {
        await using var connection = new NpgsqlConnection(cs);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }
}
