using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Tasks;
using TaskTracker.TestSupport;

namespace TaskTracker.Api.Tests.Integration;

public class TasksApiTests(TasksApiFactory factory) : IClassFixture<TasksApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---- Authentication (AC: anonymous calls get 401) ----

    [Fact]
    public async Task ListTasks_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/tasks", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ListTasks_WithGarbageToken_Returns401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.jwt");

        var response = await client.GetAsync("/api/tasks", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ---- CRUD ----

    [Fact]
    public async Task CreateTask_Returns201WithLocationThatCanBeRead()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var created = await client.PostAsJsonAsync("/api/tasks", new { title = "Write tests", description = "All of them", status = "InProgress", dueDate = "2099-01-31" }, Ct);

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        created.Headers.Location.Should().NotBeNull();
        var fetched = await client.GetFromJsonAsync<TaskResponse>(created.Headers.Location, TestJson.Options, Ct);
        fetched!.Title.Should().Be("Write tests");
        fetched.DueDate.Should().Be(new DateOnly(2099, 1, 31));
    }

    [Fact]
    public async Task CreateTask_SerialisesStatusAsStringAndDueDateAsIsoDate()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var created = await client.PostAsJsonAsync("/api/tasks", new { title = "JSON shape", dueDate = "2099-02-01" }, Ct);
        var json = await created.Content.ReadAsStringAsync(Ct);

        json.Should().Contain("\"status\":\"Todo\"").And.Contain("\"dueDate\":\"2099-02-01\"");
    }

    [Fact]
    public async Task CreateTask_WithoutTitle_Returns400ProblemWithTitleError()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", new { description = "no title" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.Should().ContainKey("title");
    }

    [Fact]
    public async Task CreateTask_WithPastDueDate_Returns400()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "Too late", dueDate = "2000-01-01" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct))!.Errors.Should().ContainKey("dueDate");
    }

    [Fact]
    public async Task CreateTask_WithOversizedTitle_Returns400()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", new { title = new string('t', 101) }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct))!.Errors["title"]
            .Should().ContainSingle().Which.Should().Be("Title must be at most 100 characters.");
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task TaskEndpoints_WithMalformedId_Return404(string method)
    {
        // The {id:guid} route constraint means "not-a-guid" matches no route.
        var client = await factory.CreateClientForNewUserAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/tasks/not-a-guid")
        {
            Content = method == "PUT" ? JsonContent.Create(new { title = "T", status = "Todo" }) : null,
        };

        var response = await client.SendAsync(request, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("\"Bogus\"")]
    [InlineData("1")]
    [InlineData("\"InProgress, Done\"")]
    public async Task CreateTask_WithUnknownStatus_Returns400(string statusJson)
    {
        var client = await factory.CreateClientForNewUserAsync();
        using var body = new StringContent($"{{\"title\":\"x\",\"status\":{statusJson}}}", System.Text.Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/tasks", body, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateTask_ReturnsUpdatedTask()
    {
        var client = await factory.CreateClientForNewUserAsync();
        var created = await CreateAsync(client, "Before");

        var response = await client.PutAsJsonAsync($"/api/tasks/{created.Id}", new { title = "After", status = "Done" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TaskResponse>(TestJson.Options, Ct);
        updated!.Title.Should().Be("After");
        updated.Status.Should().Be(Domain.Tasks.TaskItemStatus.Done);
    }

    [Fact]
    public async Task UpdateTask_WithTheUpdatedAtFromTheLastResponse_Succeeds()
    {
        // End to end: the timestamp the API returns must match what PostgreSQL stored.
        var client = await factory.CreateClientForNewUserAsync();
        var created = await CreateAsync(client, "Round trip");

        var first = await client.PutAsJsonAsync($"/api/tasks/{created.Id}", new { title = "Once", status = "Todo", updatedAt = created.UpdatedAt }, Ct);
        var afterFirst = await first.Content.ReadFromJsonAsync<TaskResponse>(TestJson.Options, Ct);
        var second = await client.PutAsJsonAsync($"/api/tasks/{created.Id}", new { title = "Twice", status = "Done", updatedAt = afterFirst!.UpdatedAt }, Ct);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UpdateTask_FromAStaleCopy_Returns409AndKeepsTheOtherChange()
    {
        var client = await factory.CreateClientForNewUserAsync();
        var created = await CreateAsync(client, "Two tabs");
        (await client.PutAsJsonAsync($"/api/tasks/{created.Id}", new { title = "Two tabs", status = "Done", updatedAt = created.UpdatedAt }, Ct))
            .EnsureSuccessStatusCode();

        var stale = await client.PutAsJsonAsync($"/api/tasks/{created.Id}", new { title = "Renamed", status = "Todo", updatedAt = created.UpdatedAt }, Ct);

        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await stale.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct))!.Errors.Should().ContainKey("updatedAt");
        var current = await client.GetFromJsonAsync<TaskResponse>($"/api/tasks/{created.Id}", TestJson.Options, Ct);
        current!.Status.Should().Be(Domain.Tasks.TaskItemStatus.Done);
        current.Title.Should().Be("Two tabs");
    }

    [Fact]
    public async Task DeleteTask_Returns204ThenTaskIsGone()
    {
        var client = await factory.CreateClientForNewUserAsync();
        var created = await CreateAsync(client, "Short-lived");

        (await client.DeleteAsync($"/api/tasks/{created.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await client.GetAsync($"/api/tasks/{created.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ---- Ownership (AC: no access to other users' tasks) ----

    [Fact]
    public async Task AnotherUser_CannotSeeChangeOrDeleteMyTask()
    {
        var me = await factory.CreateClientForNewUserAsync();
        var intruder = await factory.CreateClientForNewUserAsync();
        var mine = await CreateAsync(me, "Private");

        (await intruder.GetAsync($"/api/tasks/{mine.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await intruder.PutAsJsonAsync($"/api/tasks/{mine.Id}", new { title = "Mine now", status = "Done" }, Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await intruder.DeleteAsync($"/api/tasks/{mine.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await intruder.GetFromJsonAsync<List<TaskResponse>>("/api/tasks", TestJson.Options, Ct)).Should().BeEmpty();

        var stillMine = await me.GetFromJsonAsync<TaskResponse>($"/api/tasks/{mine.Id}", TestJson.Options, Ct);
        stillMine!.Title.Should().Be("Private");
    }

    // ---- CORS (browsers only; JWT is the real protection) ----

    [Fact]
    public async Task Preflight_FromAllowedOrigin_IsAllowed()
    {
        var response = await PreflightAsync(TestSettings.AllowedOrigin);

        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(TestSettings.AllowedOrigin);
    }

    [Fact]
    public async Task Preflight_FromOtherOrigin_GetsNoCorsHeaders()
    {
        var response = await PreflightAsync("http://evil.test");

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    // ---- Swagger (Development only) ----

    [Fact]
    public async Task OpenApiDocument_IsServedUnderTheGatewayPath()
    {
        var response = await factory.CreateClient().GetAsync("/swagger/tasks/v1.json", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).Should().Contain("/api/tasks");
    }

    // ---- Hosting ----

    [Fact]
    public void DataProtection_IsEphemeral_BecauseTheApiProtectsNothing()
    {
        // Avoids the "keys stored in a non-persisted directory" warnings at container start.
        var provider = factory.Services.GetRequiredService<IDataProtectionProvider>();

        provider.Should().BeOfType<EphemeralDataProtectionProvider>();
    }

    private static async Task<TaskResponse> CreateAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new { title }, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(TestJson.Options, Ct))!;
    }

    private async Task<HttpResponseMessage> PreflightAsync(string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/tasks");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return await factory.CreateClient().SendAsync(request, Ct);
    }
}
