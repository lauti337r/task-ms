using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Controllers;
using TaskTracker.Application.Auth;
using TaskTracker.Domain.Users;
using TaskTracker.TestSupport;

namespace TaskTracker.Api.Tests.Integration;

/// <summary>The real tasks API (Development environment) on its own fresh database.</summary>
public sealed class TasksApiFactory(PostgresContainerFixture postgres) : WebApplicationFactory<TasksController>, IAsyncLifetime
{
    private string _connectionString = "";

    public async ValueTask InitializeAsync() => _connectionString = await postgres.CreateDatabaseAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        foreach (var (key, value) in TestSettings.For(_connectionString))
        {
            builder.UseSetting(key, value);
        }
    }

    /// <summary>Creates a user directly in the database and returns a client carrying their JWT.</summary>
    public async Task<HttpClient> CreateClientForNewUserAsync()
    {
        var client = CreateClient();
        var user = new User(Guid.NewGuid(), $"user-{Guid.NewGuid():N}@example.com", "not-used", DateTimeOffset.UtcNow);
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IUserRepository>().AddAsync(user, CancellationToken.None);
        var token = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateToken(user);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
