using Npgsql;

namespace TaskTracker.Infrastructure.Persistence;

public static class SchemaMigrator
{
    public static Task<IReadOnlyList<string>> ApplyAsync(
        NpgsqlConnection connection, IReadOnlyList<MigrationScript> scripts, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
