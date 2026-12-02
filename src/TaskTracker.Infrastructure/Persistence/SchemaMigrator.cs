using Npgsql;

namespace TaskTracker.Infrastructure.Persistence;

/// <summary>
/// Minimal forward-only migration runner. Each script runs in its own
/// transaction together with its schema_migrations row, so a script is
/// either fully applied and recorded or not at all.
/// Callers must serialise concurrent runs (see DatabaseInitializer).
/// </summary>
public static class SchemaMigrator
{
    public static async Task<IReadOnlyList<string>> ApplyAsync(
        NpgsqlConnection connection, IReadOnlyList<MigrationScript> scripts, CancellationToken cancellationToken)
    {
        await using (var create = new NpgsqlCommand(
            """
            CREATE TABLE IF NOT EXISTS schema_migrations (
                version    text        PRIMARY KEY,
                applied_at timestamptz NOT NULL DEFAULT now()
            )
            """, connection))
        {
            await create.ExecuteNonQueryAsync(cancellationToken);
        }

        var alreadyApplied = await AppliedVersionsAsync(connection, cancellationToken);
        var appliedNow = new List<string>();

        foreach (var script in scripts.Where(s => !alreadyApplied.Contains(s.Version)).OrderBy(s => s.Version, StringComparer.Ordinal))
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            await using (var migrate = new NpgsqlCommand(script.Sql, connection, transaction))
            {
                await migrate.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var record = new NpgsqlCommand("INSERT INTO schema_migrations (version) VALUES (@version)", connection, transaction))
            {
                record.Parameters.AddWithValue("version", script.Version);
                await record.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            appliedNow.Add(script.Version);
        }

        return appliedNow;
    }

    private static async Task<HashSet<string>> AppliedVersionsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT version FROM schema_migrations", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var versions = new HashSet<string>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
        {
            versions.Add(reader.GetString(0));
        }

        return versions;
    }
}
