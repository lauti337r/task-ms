using Npgsql;
using TaskTracker.Domain.Tasks;
using TaskTracker.Domain.Users;
using TaskTracker.Infrastructure.Persistence;
using TaskTracker.TestSupport;

namespace TaskTracker.Infrastructure.Tests.Persistence;

public class TaskRepositoryTests(PostgresContainerFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

    private static TaskItem NewTask(Guid owner, string title = "Write report", DateOnly? due = null, DateTimeOffset? createdAt = null) => new(
        Guid.NewGuid(), owner, title, "Quarterly numbers", TaskItemStatus.InProgress, due, createdAt ?? Now, createdAt ?? Now);

    /// <summary>A migrated database with two users, Alice and Bob.</summary>
    private sealed class Scenario(NpgsqlDataSource db, Guid alice, Guid bob) : IAsyncDisposable
    {
        public TaskRepository Repository { get; } = new(db);

        public Guid Alice { get; } = alice;

        public Guid Bob { get; } = bob;

        public ValueTask DisposeAsync() => db.DisposeAsync();
    }

    private async Task<Scenario> ArrangeAsync()
    {
        var db = await MigratedDatabase.CreateAsync(postgres);
        var users = new UserRepository(db);
        var alice = new User(Guid.NewGuid(), "alice@example.com", "h", Now);
        var bob = new User(Guid.NewGuid(), "bob@example.com", "h", Now);
        await users.AddAsync(alice, Ct);
        await users.AddAsync(bob, Ct);
        return new Scenario(db, alice.Id, bob.Id);
    }

    [Fact]
    public async Task AddAsync_ThenGetAsync_RoundTripsEveryField()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice, bob) = (s.Repository, s.Alice, s.Bob);
        var task = NewTask(alice, due: new DateOnly(2026, 4, 1));

        await repository.AddAsync(task, Ct);

        (await repository.GetAsync(alice, task.Id, Ct)).Should().Be(task);
    }

    [Fact]
    public async Task AddAsync_WithNullDescriptionAndDueDate_RoundTripsNulls()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice, bob) = (s.Repository, s.Alice, s.Bob);
        var task = NewTask(alice) with { Description = null, DueDate = null };

        await repository.AddAsync(task, Ct);

        (await repository.GetAsync(alice, task.Id, Ct)).Should().Be(task);
    }

    [Fact]
    public async Task GetAsync_ForAnotherUsersTask_ReturnsNull()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice, bob) = (s.Repository, s.Alice, s.Bob);
        var task = NewTask(alice);
        await repository.AddAsync(task, Ct);

        (await repository.GetAsync(bob, task.Id, Ct)).Should().BeNull();
    }

    [Fact]
    public async Task ListAsync_ReturnsOnlyOwnersTasks_SoonestDueFirstAndUndatedLast()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice, bob) = (s.Repository, s.Alice, s.Bob);
        var undated = NewTask(alice, "undated", createdAt: Now.AddMinutes(-10));
        var later = NewTask(alice, "later", due: new DateOnly(2026, 5, 1));
        var sooner = NewTask(alice, "sooner", due: new DateOnly(2026, 4, 1));
        foreach (var t in new[] { undated, later, sooner, NewTask(bob, "bob's") })
        {
            await repository.AddAsync(t, Ct);
        }

        var list = await repository.ListAsync(alice, Ct);

        list.Select(t => t.Title).Should().Equal("sooner", "later", "undated");
    }

    [Fact]
    public async Task UpdateAsync_ForOwnTask_PersistsChangesAndReturnsTrue()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice, bob) = (s.Repository, s.Alice, s.Bob);
        var task = NewTask(alice);
        await repository.AddAsync(task, Ct);
        var changed = task with { Title = "Done it", Description = null, Status = TaskItemStatus.Done, DueDate = new DateOnly(2026, 6, 1), UpdatedAt = Now.AddHours(1) };

        (await repository.UpdateAsync(changed, task.UpdatedAt, Ct)).Should().BeTrue();

        (await repository.GetAsync(alice, task.Id, Ct)).Should().Be(changed);
    }

    [Fact]
    public async Task UpdateAsync_ForAnotherUsersTask_ReturnsFalseAndChangesNothing()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice, bob) = (s.Repository, s.Alice, s.Bob);
        var task = NewTask(alice);
        await repository.AddAsync(task, Ct);

        var hijack = task with { UserId = bob, Title = "Hijacked" };

        (await repository.UpdateAsync(hijack, task.UpdatedAt, Ct)).Should().BeFalse();
        (await repository.GetAsync(alice, task.Id, Ct))!.Title.Should().Be("Write report");
    }

    [Fact]
    public async Task UpdateAsync_WhenTaskChangedSinceItWasRead_ReturnsFalseAndKeepsTheOtherChange()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice) = (s.Repository, s.Alice);
        var task = NewTask(alice);
        await repository.AddAsync(task, Ct);
        var otherTab = task with { Status = TaskItemStatus.Done, UpdatedAt = Now.AddMinutes(1) };
        await repository.UpdateAsync(otherTab, task.UpdatedAt, Ct);

        var stale = task with { Title = "Renamed", UpdatedAt = Now.AddMinutes(2) };

        (await repository.UpdateAsync(stale, task.UpdatedAt, Ct)).Should().BeFalse();
        (await repository.GetAsync(alice, task.Id, Ct)).Should().Be(otherTab);
    }

    [Fact]
    public async Task DeleteAsync_ForOwnTask_RemovesItAndReturnsTrue()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice, bob) = (s.Repository, s.Alice, s.Bob);
        var task = NewTask(alice);
        await repository.AddAsync(task, Ct);

        (await repository.DeleteAsync(alice, task.Id, Ct)).Should().BeTrue();

        (await repository.GetAsync(alice, task.Id, Ct)).Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_ForAnotherUsersTask_ReturnsFalseAndKeepsIt()
    {
        await using var s = await ArrangeAsync();
        var (repository, alice, bob) = (s.Repository, s.Alice, s.Bob);
        var task = NewTask(alice);
        await repository.AddAsync(task, Ct);

        (await repository.DeleteAsync(bob, task.Id, Ct)).Should().BeFalse();

        (await repository.GetAsync(alice, task.Id, Ct)).Should().NotBeNull();
    }
}
