using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using TaskTracker.Application.Auth;
using TaskTracker.Application.Tasks;
using TaskTracker.Infrastructure.Persistence;
using TaskTracker.Infrastructure.Security;

namespace TaskTracker.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the application services and their infrastructure adapters.
    /// Configuration is read when services are first resolved, so test hosts
    /// can override it.
    /// </summary>
    public static IServiceCollection AddTaskTrackerCore(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddSingleton(sp =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();
            var app = Required(configuration.GetConnectionString("TaskTracker"), "ConnectionStrings:TaskTracker");
            return new DatabaseOptions
            {
                AppConnectionString = WithoutGss(app),
                MigrationConnectionString = WithoutGss(configuration.GetConnectionString("TaskTrackerMigrations") ?? app),
                SeedDemoData = sp.GetRequiredService<IHostEnvironment>().IsDevelopment(),
            };
        });
        services.AddSingleton(sp => NpgsqlDataSource.Create(sp.GetRequiredService<DatabaseOptions>().AppConnectionString));
        services.AddSingleton<DatabaseInitializer>();

        // Stateless adapters: one instance each.
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<ITaskRepository, TaskRepository>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IAuthService, AuthService>();
        return services;
    }

    // Npgsql tries GSS (Kerberos) encryption by default; the container has no
    // Kerberos library and we use password auth, so skip the probe and its error log.
    private static string WithoutGss(string connectionString) =>
        new NpgsqlConnectionStringBuilder(connectionString) { GssEncryptionMode = GssEncryptionMode.Disable }.ConnectionString;

    private static string Required(string? value, string key) =>
        string.IsNullOrWhiteSpace(value) ? throw new InvalidOperationException($"Configuration value '{key}' is missing.") : value;
}
