using TaskTracker.Application.Common;

namespace TaskTracker.Application.Tasks;

#pragma warning disable CS9113 // Stub: parameters are used once implemented.
public sealed class TaskService(ITaskRepository tasks, TimeProvider clock) : ITaskService
{
    public Task<IReadOnlyList<TaskResponse>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<TaskResponse>> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<TaskResponse>> CreateAsync(Guid userId, CreateTaskRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result<TaskResponse>> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Result> DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
