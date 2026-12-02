namespace TaskTracker.Infrastructure.Persistence;

/// <param name="Version">File name without extension, e.g. "001_init". Scripts run in ordinal order.</param>
public sealed record MigrationScript(string Version, string Sql);
