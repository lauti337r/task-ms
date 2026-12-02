using TaskTracker.Application.Common;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tasks;

/// <summary>
/// Task use cases. Every call takes the authenticated user's id, and the
/// repository only ever sees tasks owned by that user.
/// </summary>
public sealed class TaskService(ITaskRepository tasks, TimeProvider clock) : ITaskService
{
    public async Task<IReadOnlyList<TaskResponse>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var items = await tasks.ListAsync(userId, cancellationToken);
        return [.. items.Select(TaskResponse.From)];
    }

    public async Task<Result<TaskResponse>> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await tasks.GetAsync(userId, taskId, cancellationToken);
        return task is null
            ? Result<TaskResponse>.NotFound()
            : Result<TaskResponse>.Success(TaskResponse.From(task));
    }

    public async Task<Result<TaskResponse>> CreateAsync(Guid userId, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors()
            .Add("title", TaskRules.CheckTitle(request.Title))
            .Add("description", TaskRules.CheckDescription(request.Description))
            .Add("status", CheckStatus(request.Status))
            .Add("dueDate", TaskRules.CheckDueDate(request.DueDate, Today()));
        if (errors.Any)
        {
            return Result<TaskResponse>.Invalid(errors.ToDictionary());
        }

        var now = clock.GetUtcNow();
        var task = new TaskItem(
            Guid.CreateVersion7(now),
            userId,
            TaskRules.NormalizeTitle(request.Title!),
            TaskRules.NormalizeDescription(request.Description),
            request.Status ?? TaskItemStatus.Todo,
            request.DueDate,
            now,
            now);

        await tasks.AddAsync(task, cancellationToken);
        return Result<TaskResponse>.Success(TaskResponse.From(task));
    }

    public async Task<Result<TaskResponse>> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var existing = await tasks.GetAsync(userId, taskId, cancellationToken);
        if (existing is null)
        {
            return Result<TaskResponse>.NotFound();
        }

        // An overdue task stays editable: the past-date rule only applies to a new date.
        var dueDateChanged = request.DueDate != existing.DueDate;
        var errors = new ValidationErrors()
            .Add("title", TaskRules.CheckTitle(request.Title))
            .Add("description", TaskRules.CheckDescription(request.Description))
            .Add("status", request.Status is null ? "Status is required." : CheckStatus(request.Status))
            .Add("dueDate", dueDateChanged ? TaskRules.CheckDueDate(request.DueDate, Today()) : null);
        if (errors.Any)
        {
            return Result<TaskResponse>.Invalid(errors.ToDictionary());
        }

        var updated = existing with
        {
            Title = TaskRules.NormalizeTitle(request.Title!),
            Description = TaskRules.NormalizeDescription(request.Description),
            Status = request.Status!.Value,
            DueDate = request.DueDate,
            UpdatedAt = clock.GetUtcNow(),
        };

        // False means it was deleted between the read and the write.
        return await tasks.UpdateAsync(updated, cancellationToken)
            ? Result<TaskResponse>.Success(TaskResponse.From(updated))
            : Result<TaskResponse>.NotFound();
    }

    public async Task<Result> DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken) =>
        await tasks.DeleteAsync(userId, taskId, cancellationToken)
            ? Result.Success()
            : Result.NotFound();

    // The JSON enum converter can bind comma lists ("InProgress, Done") to undefined values.
    private static string? CheckStatus(TaskItemStatus? status) =>
        status is null || Enum.IsDefined(status.Value) ? null : "Status must be Todo, InProgress or Done.";

    /// <summary>Today's date in the server's time zone (DECISIONS.md D7).</summary>
    private DateOnly Today() => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
