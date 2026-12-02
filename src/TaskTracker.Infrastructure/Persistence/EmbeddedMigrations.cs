namespace TaskTracker.Infrastructure.Persistence;

/// <summary>The SQL files in db/migrations, embedded into this assembly at build time.</summary>
public static class EmbeddedMigrations
{
    private const string Prefix = "Migrations.";
    private const string Suffix = ".sql";

    public static IReadOnlyList<MigrationScript> Load()
    {
        var assembly = typeof(EmbeddedMigrations).Assembly;
        return
        [
            .. assembly.GetManifestResourceNames()
                .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(Suffix, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .Select(name =>
                {
                    using var stream = assembly.GetManifestResourceStream(name)!;
                    using var reader = new StreamReader(stream);
                    return new MigrationScript(name[Prefix.Length..^Suffix.Length], reader.ReadToEnd());
                }),
        ];
    }
}
