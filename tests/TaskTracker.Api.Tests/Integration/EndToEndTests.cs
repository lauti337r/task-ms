using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskTracker.Api.Controllers;
using TaskTracker.Application.Auth;
using TaskTracker.Application.Tasks;
using TaskTracker.Auth.Api.Controllers;
using TaskTracker.Domain.Tasks;
using TaskTracker.TestSupport;

namespace TaskTracker.Api.Tests.Integration;

/// <summary>
/// The one end-to-end integration test the brief asks for: both real APIs
/// share one database, and a token issued by auth-api is accepted by tasks-api.
/// </summary>
public class EndToEndTests(PostgresContainerFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Host<TEntryPoint>(string connectionString) : WebApplicationFactory<TEntryPoint>
        where TEntryPoint : class
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            foreach (var (key, value) in TestSettings.For(connectionString))
            {
                builder.UseSetting(key, value);
            }
        }
    }

    [Fact]
    public async Task Register_Login_Create_Read_Update_Delete()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var authApi = new Host<AuthController>(connectionString);
        await using var tasksApi = new Host<TasksController>(connectionString);
        var auth = authApi.CreateClient();
        var tasks = tasksApi.CreateClient();
        var email = $"e2e-{Guid.NewGuid():N}@example.com";

        // Register
        var register = await auth.PostAsJsonAsync("/api/auth/register", new { email, password = "Journey123" }, Ct);
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        // Login, then use the token against the *other* API
        var login = await auth.PostAsJsonAsync("/api/auth/login", new { email, password = "Journey123" }, Ct);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>(Ct))!.Token;
        tasks.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create
        var create = await tasks.PostAsJsonAsync("/api/tasks", new { title = "Ship it", dueDate = "2099-12-31" }, Ct);
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var location = create.Headers.Location!;

        // Read (single and list)
        var read = await tasks.GetFromJsonAsync<TaskResponse>(location, TestJson.Options, Ct);
        read!.Title.Should().Be("Ship it");
        read.Status.Should().Be(TaskItemStatus.Todo);
        (await tasks.GetFromJsonAsync<List<TaskResponse>>("/api/tasks", TestJson.Options, Ct)).Should().ContainSingle();

        // Update (complete it)
        var update = await tasks.PutAsJsonAsync(location, new { title = "Shipped", status = "Done", dueDate = "2099-12-31" }, Ct);
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        (await tasks.GetFromJsonAsync<TaskResponse>(location, TestJson.Options, Ct))!.Status.Should().Be(TaskItemStatus.Done);

        // Delete
        (await tasks.DeleteAsync(location, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await tasks.GetAsync(location, Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
