namespace TaskTracker.Infrastructure.Persistence;

/// <summary>The SQL files in db/migrations, embedded into this assembly at build time.</summary>
public static class EmbeddedMigrations
{
    public static IReadOnlyList<MigrationScript> Load() => throw new NotImplementedException();
}
