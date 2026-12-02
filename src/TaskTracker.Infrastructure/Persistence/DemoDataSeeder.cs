using Npgsql;
using NpgsqlTypes;
using TaskTracker.Application.Auth;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Infrastructure.Persistence;

/// <summary>
/// Development-only demo data. Idempotent: a user that already exists is
/// skipped together with their tasks, so a restart never duplicates rows
/// or brings back tasks the user deleted. Due dates are relative to
/// today (server time zone), so "overdue" stays overdue on any day.
/// </summary>
internal static class DemoDataSeeder
{
    private sealed record SeedTask(string Title, string? Description, TaskItemStatus Status, int? DueInDays);

    private sealed record SeedUser(Guid Id, string Email, string Password, SeedTask[] Tasks);

    private static readonly SeedUser[] Users =
    [
        new(Guid.Parse("0193a000-0000-7000-8000-000000000001"), "demo@tasktracker.dev", "Demo1234!",
        [
            new("Prepare quarterly report", "Pull the numbers from finance and draft the summary slide.", TaskItemStatus.InProgress, 2),
            new("Renew passport", "Book an appointment and bring two photos.", TaskItemStatus.Todo, -3),
            new("Book dentist appointment", null, TaskItemStatus.Todo, 7),
            new("Read chapter 5 of Clean Architecture", "No rush; whenever there is a quiet evening.", TaskItemStatus.Todo, null),
            new("Plan team offsite", "Shortlist three venues and send a poll.", TaskItemStatus.InProgress, 14),
            new("Pay electricity bill", null, TaskItemStatus.Done, -1),
            new("Set up home office desk", "Monitor arm and cable tray installed.", TaskItemStatus.Done, null),
        ]),
        new(Guid.Parse("0193a000-0000-7000-8000-000000000002"), "other@tasktracker.dev", "Other1234!",
        [
            new("Water the plants", null, TaskItemStatus.Todo, 1),
            new("Call the bank about the card", "Ask about the new contactless limit.", TaskItemStatus.InProgress, null),
            new("Return library books", null, TaskItemStatus.Done, -2),
        ]),
    ];

    /// <returns>The number of users created.</returns>
    public static async Task<int> SeedAsync(NpgsqlConnection connection, IPasswordHasher hasher, TimeProvider clock, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var created = 0;

        foreach (var user in Users)
        {
            if (await UserExistsAsync(connection, user.Email, cancellationToken))
            {
                continue;
            }

            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            await using (var insertUser = new NpgsqlCommand(
                "INSERT INTO users (id, email, password_hash, created_at) VALUES (@id, @email, @hash, @now)", connection, transaction))
            {
                insertUser.Parameters.AddWithValue("id", user.Id);
                insertUser.Parameters.AddWithValue("email", user.Email);
                insertUser.Parameters.AddWithValue("hash", hasher.Hash(user.Password));
                insertUser.Parameters.AddWithValue("now", now);
                await insertUser.ExecuteNonQueryAsync(cancellationToken);
            }

            foreach (var task in user.Tasks)
            {
                await using var insertTask = new NpgsqlCommand(
                    """
                    INSERT INTO tasks (id, user_id, title, description, status, due_date, created_at, updated_at)
                    VALUES (@id, @user_id, @title, @description, @status, @due_date, @now, @now)
                    """, connection, transaction);
                insertTask.Parameters.AddWithValue("id", Guid.CreateVersion7(now));
                insertTask.Parameters.AddWithValue("user_id", user.Id);
                insertTask.Parameters.AddWithValue("title", task.Title);
                insertTask.Parameters.Add(new NpgsqlParameter("description", NpgsqlDbType.Text) { Value = (object?)task.Description ?? DBNull.Value });
                insertTask.Parameters.AddWithValue("status", task.Status.ToString());
                insertTask.Parameters.Add(new NpgsqlParameter("due_date", NpgsqlDbType.Date)
                {
                    Value = task.DueInDays is int days ? today.AddDays(days) : DBNull.Value,
                });
                insertTask.Parameters.AddWithValue("now", now);
                await insertTask.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            created++;
        }

        return created;
    }

    private static async Task<bool> UserExistsAsync(NpgsqlConnection connection, string email, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT EXISTS (SELECT 1 FROM users WHERE lower(email) = lower(@email))", connection);
        command.Parameters.AddWithValue("email", email);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
