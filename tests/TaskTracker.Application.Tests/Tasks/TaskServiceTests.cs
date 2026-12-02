using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TaskTracker.Application.Common;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tests.Tasks;

public class TaskServiceTests
{
    // 01:00 UTC on 10 March is still 9 March in the server's UTC-3 zone.
    private static readonly DateTimeOffset UtcNow = new(2026, 3, 10, 1, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly ServerToday = new(2026, 3, 9);
    private static readonly TimeZoneInfo ServerZone =
        TimeZoneInfo.CreateCustomTimeZone("Test-03", TimeSpan.FromHours(-3), "Test-03", "Test-03");

    private static readonly Guid Owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly ITaskRepository _repository = Substitute.For<ITaskRepository>();
    private readonly FakeTimeProvider _clock = new(UtcNow);
    private readonly TaskService _service;

    public TaskServiceTests()
    {
        _clock.SetLocalTimeZone(ServerZone);
        _service = new TaskService(_repository, _clock);
    }

    private static TaskItem ExistingTask(DateOnly? dueDate = null) => new(
        Guid.Parse("22222222-2222-2222-2222-222222222222"),
        Owner,
        "Existing",
        "Old description",
        TaskItemStatus.Todo,
        dueDate,
        UtcNow.AddDays(-5),
        UtcNow.AddDays(-5));

    // ---- Create ----

    [Fact]
    public async Task CreateAsync_WithValidRequest_SavesNormalisedTaskForOwner()
    {
        var request = new CreateTaskRequest
        {
            Title = "  Buy milk  ",
            Description = "   ",
            Status = TaskItemStatus.InProgress,
            DueDate = ServerToday,
        };

        var result = await _service.CreateAsync(Owner, request, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
        await _repository.Received(1).AddAsync(
            Arg.Is<TaskItem>(t =>
                t.UserId == Owner &&
                t.Title == "Buy milk" &&
                t.Description == null &&
                t.Status == TaskItemStatus.InProgress &&
                t.DueDate == ServerToday &&
                t.CreatedAt == UtcNow &&
                t.UpdatedAt == UtcNow &&
                t.Id != Guid.Empty),
            Ct);
        result.Value!.Title.Should().Be("Buy milk");
    }

    [Fact]
    public async Task CreateAsync_WithoutStatus_DefaultsToTodo()
    {
        var result = await _service.CreateAsync(Owner, new CreateTaskRequest { Title = "Call mum" }, Ct);

        result.Value!.Status.Should().Be(TaskItemStatus.Todo);
    }

    [Fact]
    public async Task CreateAsync_WithInvalidFields_ReturnsEveryErrorAndSavesNothing()
    {
        var request = new CreateTaskRequest
        {
            Title = " ",
            Description = new string('d', 501),
            DueDate = ServerToday.AddDays(-1),
        };

        var result = await _service.CreateAsync(Owner, request, Ct);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.Errors.Should().ContainKeys("title", "description", "dueDate");
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, Ct);
    }

    [Fact]
    public async Task CreateAsync_WithUndefinedStatusValue_ReturnsInvalid()
    {
        // System.Text.Json can bind "InProgress, Done" to (TaskItemStatus)3.
        var request = new CreateTaskRequest { Title = "T", Status = (TaskItemStatus)3 };

        var result = await _service.CreateAsync(Owner, request, Ct);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.Errors.Should().ContainKey("status");
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, Ct);
    }

    [Fact]
    public async Task CreateAsync_DueToday_UsesServerTimeZoneNotUtc()
    {
        // In UTC it is already 10 March, so 9 March would look like the past.
        var result = await _service.CreateAsync(Owner, new CreateTaskRequest { Title = "T", DueDate = ServerToday }, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
    }

    // ---- Read ----

    [Fact]
    public async Task ListAsync_ReturnsOnlyTheOwnersTasksFromRepository()
    {
        var task = ExistingTask();
        _repository.ListAsync(Owner, Ct).Returns([task]);

        var result = await _service.ListAsync(Owner, Ct);

        result.Should().ContainSingle().Which.Should().Be(TaskResponse.From(task));
    }

    [Fact]
    public async Task GetAsync_WhenOwnerHasTask_ReturnsIt()
    {
        var task = ExistingTask();
        _repository.GetAsync(Owner, task.Id, Ct).Returns(task);

        var result = await _service.GetAsync(Owner, task.Id, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
        result.Value.Should().Be(TaskResponse.From(task));
    }

    [Fact]
    public async Task GetAsync_WhenTaskMissingOrNotOwned_ReturnsNotFound()
    {
        _repository.GetAsync(Owner, Arg.Any<Guid>(), Ct).Returns((TaskItem?)null);

        var result = await _service.GetAsync(Owner, Guid.NewGuid(), Ct);

        result.Status.Should().Be(ResultStatus.NotFound);
    }

    // ---- Update ----

    [Fact]
    public async Task UpdateAsync_WithValidRequest_ReplacesFieldsAndBumpsUpdatedAt()
    {
        var existing = ExistingTask();
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing);
        _repository.UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<DateTimeOffset>(), Ct).Returns(true);
        var request = new UpdateTaskRequest
        {
            Title = " New title ",
            Description = "New description",
            Status = TaskItemStatus.Done,
            DueDate = ServerToday.AddDays(3),
        };

        var result = await _service.UpdateAsync(Owner, existing.Id, request, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
        var expected = existing with
        {
            Title = "New title",
            Description = "New description",
            Status = TaskItemStatus.Done,
            DueDate = ServerToday.AddDays(3),
            UpdatedAt = UtcNow,
        };
        await _repository.Received(1).UpdateAsync(expected, existing.UpdatedAt, Ct);
        result.Value.Should().Be(TaskResponse.From(expected));
    }

    [Fact]
    public async Task UpdateAsync_KeepingAnOverdueDueDate_IsAllowed()
    {
        var overdue = ExistingTask(dueDate: ServerToday.AddDays(-2));
        _repository.GetAsync(Owner, overdue.Id, Ct).Returns(overdue);
        _repository.UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<DateTimeOffset>(), Ct).Returns(true);
        var request = new UpdateTaskRequest { Title = "Still late", Status = TaskItemStatus.Done, DueDate = overdue.DueDate };

        var result = await _service.UpdateAsync(Owner, overdue.Id, request, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
    }

    [Fact]
    public async Task UpdateAsync_ChangingDueDateToThePast_ReturnsInvalid()
    {
        var existing = ExistingTask(dueDate: ServerToday.AddDays(5));
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing);
        var request = new UpdateTaskRequest { Title = "T", Status = TaskItemStatus.Todo, DueDate = ServerToday.AddDays(-1) };

        var result = await _service.UpdateAsync(Owner, existing.Id, request, Ct);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.Errors.Should().ContainKey("dueDate");
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, Ct);
    }

    [Fact]
    public async Task UpdateAsync_WithoutStatus_ReturnsInvalid()
    {
        var existing = ExistingTask();
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing);

        var result = await _service.UpdateAsync(Owner, existing.Id, new UpdateTaskRequest { Title = "T" }, Ct);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.Errors.Should().ContainKey("status");
    }

    [Fact]
    public async Task UpdateAsync_WithUndefinedStatusValue_ReturnsInvalid()
    {
        var existing = ExistingTask();
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing);

        var result = await _service.UpdateAsync(Owner, existing.Id, new UpdateTaskRequest { Title = "T", Status = (TaskItemStatus)42 }, Ct);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.Errors.Should().ContainKey("status");
    }

    [Fact]
    public async Task UpdateAsync_WhenTaskMissingOrNotOwned_ReturnsNotFound()
    {
        _repository.GetAsync(Owner, Arg.Any<Guid>(), Ct).Returns((TaskItem?)null);
        var request = new UpdateTaskRequest { Title = "T", Status = TaskItemStatus.Todo };

        var result = await _service.UpdateAsync(Owner, Guid.NewGuid(), request, Ct);

        result.Status.Should().Be(ResultStatus.NotFound);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, Ct);
    }

    [Fact]
    public async Task UpdateAsync_WhenTaskDeletedMeanwhile_ReturnsNotFound()
    {
        var existing = ExistingTask();
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing, (TaskItem?)null);
        _repository.UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<DateTimeOffset>(), Ct).Returns(false);
        var request = new UpdateTaskRequest { Title = "T", Status = TaskItemStatus.Todo };

        var result = await _service.UpdateAsync(Owner, existing.Id, request, Ct);

        result.Status.Should().Be(ResultStatus.NotFound);
    }

    // ---- Lost updates (report B2: a second tab silently undid a change) ----

    [Fact]
    public async Task UpdateAsync_WithStaleUpdatedAt_ReturnsConflictAndSavesNothing()
    {
        var existing = ExistingTask();
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing);
        var request = new UpdateTaskRequest { Title = "T", Status = TaskItemStatus.Todo, UpdatedAt = existing.UpdatedAt.AddSeconds(-30) };

        var result = await _service.UpdateAsync(Owner, existing.Id, request, Ct);

        result.Status.Should().Be(ResultStatus.Conflict);
        result.Errors.Should().ContainKey("updatedAt");
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, Ct);
    }

    [Fact]
    public async Task UpdateAsync_WithCurrentUpdatedAt_Saves()
    {
        var existing = ExistingTask();
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing);
        _repository.UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<DateTimeOffset>(), Ct).Returns(true);
        var request = new UpdateTaskRequest { Title = "T", Status = TaskItemStatus.Done, UpdatedAt = existing.UpdatedAt.ToOffset(TimeSpan.FromHours(-3)) };

        var result = await _service.UpdateAsync(Owner, existing.Id, request, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
    }

    [Fact]
    public async Task UpdateAsync_WhenChangedBetweenReadAndWrite_ReturnsConflict()
    {
        var existing = ExistingTask();
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing);
        _repository.UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<DateTimeOffset>(), Ct).Returns(false);
        var request = new UpdateTaskRequest { Title = "T", Status = TaskItemStatus.Todo };

        var result = await _service.UpdateAsync(Owner, existing.Id, request, Ct);

        result.Status.Should().Be(ResultStatus.Conflict);
        result.Errors.Should().ContainKey("updatedAt");
    }

    [Fact]
    public async Task Timestamps_AreRoundedToMicroseconds_SoTheyMatchWhatPostgresStores()
    {
        // Otherwise the updatedAt in a response never equals the stored one and every next save conflicts.
        _clock.Advance(TimeSpan.FromTicks(7));
        var existing = ExistingTask();
        _repository.GetAsync(Owner, existing.Id, Ct).Returns(existing);
        _repository.UpdateAsync(Arg.Any<TaskItem>(), Arg.Any<DateTimeOffset>(), Ct).Returns(true);

        var created = await _service.CreateAsync(Owner, new CreateTaskRequest { Title = "T" }, Ct);
        var updated = await _service.UpdateAsync(Owner, existing.Id, new UpdateTaskRequest { Title = "T", Status = TaskItemStatus.Todo }, Ct);

        created.Value!.CreatedAt.Should().Be(UtcNow);
        created.Value.UpdatedAt.Should().Be(UtcNow);
        updated.Value!.UpdatedAt.Should().Be(UtcNow);
    }

    // ---- Delete ----

    [Fact]
    public async Task DeleteAsync_WhenOwnerHasTask_ReturnsSuccess()
    {
        var id = Guid.NewGuid();
        _repository.DeleteAsync(Owner, id, Ct).Returns(true);

        var result = await _service.DeleteAsync(Owner, id, Ct);

        result.Status.Should().Be(ResultStatus.Ok);
    }

    [Fact]
    public async Task DeleteAsync_WhenTaskMissingOrNotOwned_ReturnsNotFound()
    {
        _repository.DeleteAsync(Owner, Arg.Any<Guid>(), Ct).Returns(false);

        var result = await _service.DeleteAsync(Owner, Guid.NewGuid(), Ct);

        result.Status.Should().Be(ResultStatus.NotFound);
    }
}
