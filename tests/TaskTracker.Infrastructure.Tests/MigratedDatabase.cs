using Npgsql;
using TaskTracker.Infrastructure.Persistence;
using TaskTracker.TestSupport;

namespace TaskTracker.Infrastructure.Tests;

internal static class MigratedDatabase
{
    /// <summary>A fresh database with every migration applied.</summary>
    public static async Task<NpgsqlDataSource> CreateAsync(PostgresContainerFixture postgres)
    {
        var dataSource = NpgsqlDataSource.Create(await postgres.CreateDatabaseAsync());
        await using var connection = await dataSource.OpenConnectionAsync();
        await SchemaMigrator.ApplyAsync(connection, EmbeddedMigrations.Load(), CancellationToken.None);
        return dataSource;
    }
}
