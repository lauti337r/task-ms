using Npgsql;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Infrastructure.Persistence;

#pragma warning disable CS9113 // Stub: parameters are used once implemented.
public sealed class TaskRepository(NpgsqlDataSource dataSource) : ITaskRepository
{
    public Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<TaskItem?> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task AddAsync(TaskItem task, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<bool> UpdateAsync(TaskItem task, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<bool> DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken) => throw new NotImplementedException();
}
