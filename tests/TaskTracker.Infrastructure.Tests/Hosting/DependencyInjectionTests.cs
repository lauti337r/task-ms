using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Npgsql;
using TaskTracker.Infrastructure.Persistence;

namespace TaskTracker.Infrastructure.Tests.Hosting;

public class DependencyInjectionTests
{
    private static DatabaseOptions Resolve(string environment)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TaskTracker"] = "Host=db;Database=tasktracker;Username=app;Password=x",
                ["ConnectionStrings:TaskTrackerMigrations"] = "Host=db;Database=tasktracker;Username=migrator;Password=y",
            })
            .Build();
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environment })
            .AddTaskTrackerCore();
        return services.BuildServiceProvider().GetRequiredService<DatabaseOptions>();
    }

    [Fact]
    public void DatabaseOptions_DisableGssEncryption_SoNpgsqlDoesNotProbeForKerberos()
    {
        var options = Resolve(Environments.Production);

        new NpgsqlConnectionStringBuilder(options.AppConnectionString).GssEncryptionMode.Should().Be(GssEncryptionMode.Disable);
        new NpgsqlConnectionStringBuilder(options.MigrationConnectionString).GssEncryptionMode.Should().Be(GssEncryptionMode.Disable);
    }

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Production", false)]
    public void DatabaseOptions_SeedDemoDataOnlyInDevelopment(string environment, bool expected)
    {
        Resolve(environment).SeedDemoData.Should().Be(expected);
    }
}
