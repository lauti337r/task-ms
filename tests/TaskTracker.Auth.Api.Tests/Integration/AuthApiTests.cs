using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using TaskTracker.Application.Auth;
using TaskTracker.TestSupport;

namespace TaskTracker.Auth.Api.Tests.Integration;

public class AuthApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    [Fact]
    public async Task Register_Returns201WithProfileAndLocation()
    {
        var email = NewEmail();

        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new { email, password = "Secret123" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().Be("/api/auth/me");
        var profile = await response.Content.ReadFromJsonAsync<UserResponse>(Ct);
        profile!.Email.Should().Be(email);
        (await response.Content.ReadAsStringAsync(Ct)).Should().NotContainEquivalentOf("password");
    }

    [Fact]
    public async Task Register_StoresAHashNotThePassword()
    {
        var email = NewEmail();
        await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new { email, password = "Secret123" }, Ct);

        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand("SELECT password_hash FROM users WHERE email = @email", connection);
        command.Parameters.AddWithValue("email", email);
        var stored = (string)(await command.ExecuteScalarAsync(Ct))!;

        stored.Should().StartWith("PBKDF2-SHA256$").And.NotContain("Secret123");
    }

    [Fact]
    public async Task Register_SameEmailDifferentCase_Returns409()
    {
        var email = NewEmail();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Secret123" }, Ct);

        var response = await client.PostAsJsonAsync("/api/auth/register", new { email = email.ToUpperInvariant(), password = "Secret123" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct))!.Errors.Should().ContainKey("email");
    }

    [Fact]
    public async Task Register_WithInvalidEmailAndWeakPassword_Returns400WithBothErrors()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new { email = "nope", password = "short" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct))!.Errors.Should().ContainKeys("email", "password");
    }

    [Fact]
    public async Task Login_AfterRegister_ReturnsTokenThatUnlocksMe()
    {
        var email = NewEmail();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Secret123" }, Ct);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Secret123" }, Ct);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = await login.Content.ReadFromJsonAsync<TokenResponse>(Ct);
        token!.ExpiresAt.Should().BeAfter(DateTimeOffset.UtcNow);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        var me = await client.GetFromJsonAsync<UserResponse>("/api/auth/me", Ct);
        me!.Email.Should().Be(email);
    }

    [Fact]
    public async Task Login_WithSeededDemoUser_Succeeds()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "demo@tasktracker.dev", password = "Demo1234!" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401Problem()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "demo@tasktracker.dev", password = "Wrong1234" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        (await factory.CreateClient().GetAsync("/api/auth/me", Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Public_IsAvailableAnonymously()
    {
        (await factory.CreateClient().GetAsync("/api/auth/public", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OpenApiDocument_IsServedUnderTheGatewayPath()
    {
        var response = await factory.CreateClient().GetAsync("/swagger/auth/v1.json", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).Should().Contain("/api/auth/login");
    }
}
