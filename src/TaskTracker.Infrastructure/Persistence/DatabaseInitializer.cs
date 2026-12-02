using Microsoft.Extensions.Logging;
using Npgsql;
using TaskTracker.Application.Auth;

namespace TaskTracker.Infrastructure.Persistence;

/// <summary>
/// Runs once at API startup: migrate, then (Development only) seed.
/// Both APIs call it, so the work is serialised with a PostgreSQL
/// session-level advisory lock (DECISIONS.md D12): whichever API gets
/// the lock first does the work, the other waits and then finds nothing to do.
/// </summary>
public sealed partial class DatabaseInitializer(
    DatabaseOptions options, IPasswordHasher hasher, TimeProvider clock, ILogger<DatabaseInitializer> logger)
{
    // Arbitrary application-wide lock id ("TASKTRKR" in ASCII).
    private const long AdvisoryLockKey = 0x5441534B54524B52;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(options.MigrationConnectionString);
        await connection.OpenAsync(cancellationToken);

        await ExecuteLockAsync(connection, "SELECT pg_advisory_lock(@key)", cancellationToken);
        try
        {
            var applied = await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), cancellationToken);
            LogMigrations(applied.Count, applied);

            if (options.SeedDemoData)
            {
                var seededUsers = await DemoDataSeeder.SeedAsync(connection, hasher, clock, cancellationToken);
                LogSeed(seededUsers);
            }
        }
        finally
        {
            // Closing the connection would release it too; unlocking keeps intent explicit.
            await ExecuteLockAsync(connection, "SELECT pg_advisory_unlock(@key)", CancellationToken.None);
        }
    }

    private static async Task ExecuteLockAsync(NpgsqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("key", AdvisoryLockKey);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations applied: {Count} {Versions}")]
    private partial void LogMigrations(int count, IReadOnlyList<string> versions);

    [LoggerMessage(Level = LogLevel.Information, Message = "Demo seed: {Count} user(s) created")]
    private partial void LogSeed(int count);
}
