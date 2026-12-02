using TaskTracker.Application.Common;

namespace TaskTracker.Application.Tasks;

public interface ITaskService
{
    Task<IReadOnlyList<TaskResponse>> ListAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result<TaskResponse>> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);

    Task<Result<TaskResponse>> CreateAsync(Guid userId, CreateTaskRequest request, CancellationToken cancellationToken);

    Task<Result<TaskResponse>> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);
}
