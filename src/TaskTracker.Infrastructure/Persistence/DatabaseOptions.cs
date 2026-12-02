namespace TaskTracker.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    /// <summary>Least-privilege role used for every request (DML only).</summary>
    public required string AppConnectionString { get; init; }

    /// <summary>Schema-owner role used only at startup for migrations and seeding.</summary>
    public required string MigrationConnectionString { get; init; }

    /// <summary>True in Development: create the demo users and their tasks.</summary>
    public bool SeedDemoData { get; init; }
}
