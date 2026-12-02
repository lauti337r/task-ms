using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tasks;

/// <summary>
/// Persistence port for tasks. Every query is scoped to the owner, so a task
/// that belongs to someone else is indistinguishable from one that does not exist.
/// </summary>
public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken);

    Task<TaskItem?> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);

    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>Saves <paramref name="task"/> only if it is still at <paramref name="expectedUpdatedAt"/>.</summary>
    /// <returns>False when no task with that id exists for that owner, or it changed since it was read.</returns>
    Task<bool> UpdateAsync(TaskItem task, DateTimeOffset expectedUpdatedAt, CancellationToken cancellationToken);

    /// <returns>False when no task with that id exists for that owner.</returns>
    Task<bool> DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);
}
