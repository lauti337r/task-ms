using Npgsql;
using NpgsqlTypes;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Infrastructure.Persistence;

/// <summary>
/// Tasks table access with hand-written, parameterised SQL. Every statement
/// filters on user_id, so ownership is enforced in the database query itself.
/// </summary>
public sealed class TaskRepository(NpgsqlDataSource dataSource) : ITaskRepository
{
    private const string SelectColumns =
        "SELECT id, user_id, title, description, status, due_date, created_at, updated_at FROM tasks";

    public async Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            $"{SelectColumns} WHERE user_id = @user_id ORDER BY due_date ASC NULLS LAST, created_at ASC");
        command.Parameters.AddWithValue("user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var tasks = new List<TaskItem>();
        while (await reader.ReadAsync(cancellationToken))
        {
            tasks.Add(Map(reader));
        }

        return tasks;
    }

    public async Task<TaskItem?> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand($"{SelectColumns} WHERE id = @id AND user_id = @user_id");
        command.Parameters.AddWithValue("id", taskId);
        command.Parameters.AddWithValue("user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            """
            INSERT INTO tasks (id, user_id, title, description, status, due_date, created_at, updated_at)
            VALUES (@id, @user_id, @title, @description, @status, @due_date, @created_at, @updated_at)
            """);
        AddParameters(command, task);
        command.Parameters.AddWithValue("created_at", task.CreatedAt);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(TaskItem task, DateTimeOffset expectedUpdatedAt, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            """
            UPDATE tasks
            SET title = @title, description = @description, status = @status,
                due_date = @due_date, updated_at = @updated_at
            WHERE id = @id AND user_id = @user_id AND updated_at = @expected_updated_at
            """);
        AddParameters(command, task);
        command.Parameters.AddWithValue("expected_updated_at", expectedUpdatedAt);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("DELETE FROM tasks WHERE id = @id AND user_id = @user_id");
        command.Parameters.AddWithValue("id", taskId);
        command.Parameters.AddWithValue("user_id", userId);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static void AddParameters(NpgsqlCommand command, TaskItem task)
    {
        command.Parameters.AddWithValue("id", task.Id);
        command.Parameters.AddWithValue("user_id", task.UserId);
        command.Parameters.AddWithValue("title", task.Title);
        command.Parameters.Add(new NpgsqlParameter("description", NpgsqlDbType.Text) { Value = (object?)task.Description ?? DBNull.Value });
        command.Parameters.AddWithValue("status", task.Status.ToString());
        command.Parameters.Add(new NpgsqlParameter("due_date", NpgsqlDbType.Date) { Value = (object?)task.DueDate ?? DBNull.Value });
        command.Parameters.AddWithValue("updated_at", task.UpdatedAt);
    }

    private static TaskItem Map(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetGuid(1),
        reader.GetString(2),
        reader.IsDBNull(3) ? null : reader.GetString(3),
        Enum.Parse<TaskItemStatus>(reader.GetString(4)),
        reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5),
        reader.GetFieldValue<DateTimeOffset>(6),
        reader.GetFieldValue<DateTimeOffset>(7));
}
