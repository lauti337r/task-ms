using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskTracker.Auth.Api.Controllers;
using TaskTracker.TestSupport;

namespace TaskTracker.Auth.Api.Tests.Integration;

/// <summary>The real auth API (Development, so the demo users are seeded) on its own fresh database.</summary>
public sealed class AuthApiFactory(PostgresContainerFixture postgres) : WebApplicationFactory<AuthController>, IAsyncLifetime
{
    public string ConnectionString { get; private set; } = "";

    public async ValueTask InitializeAsync() => ConnectionString = await postgres.CreateDatabaseAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        foreach (var (key, value) in TestSettings.For(ConnectionString))
        {
            builder.UseSetting(key, value);
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
