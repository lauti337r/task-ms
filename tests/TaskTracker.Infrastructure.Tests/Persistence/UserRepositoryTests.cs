using TaskTracker.Domain.Users;
using TaskTracker.Infrastructure.Persistence;
using TaskTracker.TestSupport;

namespace TaskTracker.Infrastructure.Tests.Persistence;

public class UserRepositoryTests(PostgresContainerFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset CreatedAt = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private static User NewUser(string email = "demo@tasktracker.dev") => new(Guid.NewGuid(), email, "PBKDF2$hash", CreatedAt);

    [Fact]
    public async Task AddAsync_ThenGetByEmail_ReturnsSameUser()
    {
        await using var db = await MigratedDatabase.CreateAsync(postgres);
        var repository = new UserRepository(db);
        var user = NewUser();

        (await repository.AddAsync(user, Ct)).Should().BeTrue();

        (await repository.GetByEmailAsync("demo@tasktracker.dev", Ct)).Should().Be(user);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsUserOrNull()
    {
        await using var db = await MigratedDatabase.CreateAsync(postgres);
        var repository = new UserRepository(db);
        var user = NewUser();
        await repository.AddAsync(user, Ct);

        (await repository.GetByIdAsync(user.Id, Ct)).Should().Be(user);
        (await repository.GetByIdAsync(Guid.NewGuid(), Ct)).Should().BeNull();
    }

    [Fact]
    public async Task GetByEmailAsync_WhenUnknown_ReturnsNull()
    {
        await using var db = await MigratedDatabase.CreateAsync(postgres);

        (await new UserRepository(db).GetByEmailAsync("nobody@example.com", Ct)).Should().BeNull();
    }

    [Fact]
    public async Task AddAsync_WithEmailDifferingOnlyByCase_ReturnsFalse()
    {
        await using var db = await MigratedDatabase.CreateAsync(postgres);
        var repository = new UserRepository(db);
        await repository.AddAsync(NewUser("demo@tasktracker.dev"), Ct);

        var added = await repository.AddAsync(NewUser("DEMO@tasktracker.dev"), Ct);

        added.Should().BeFalse();
    }

    [Fact]
    public async Task GetByEmailAsync_WithSqlInjectionAttempt_TreatsItAsData()
    {
        await using var db = await MigratedDatabase.CreateAsync(postgres);
        var repository = new UserRepository(db);
        await repository.AddAsync(NewUser(), Ct);

        var result = await repository.GetByEmailAsync("' OR '1'='1", Ct);

        result.Should().BeNull();
    }
}
