using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskTracker.Web.Controllers;

namespace TaskTracker.Web.Tests;

public class WebHostTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class WebFactory(string? apiBaseUrl) : WebApplicationFactory<ConfigController>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            if (apiBaseUrl is not null)
            {
                builder.UseSetting("ApiBaseUrl", apiBaseUrl);
            }
        }
    }

    [Fact]
    public async Task ConfigJson_ReturnsApiBaseUrlFromEnvironment()
    {
        await using var factory = new WebFactory("http://example.test:3700");

        var config = await factory.CreateClient().GetFromJsonAsync<ClientConfig>("/config.json", Ct);

        config!.ApiBaseUrl.Should().Be("http://example.test:3700");
    }

    [Fact]
    public async Task ConfigJson_IsNotCached()
    {
        await using var factory = new WebFactory("http://example.test:3700");

        var response = await factory.CreateClient().GetAsync("/config.json", Ct);

        response.Headers.CacheControl!.NoStore.Should().BeTrue("a changed PUBLIC_HOST must reach browsers on the next load");
    }

    [Fact]
    public async Task ConfigJson_WithoutSetting_DefaultsToSameOrigin()
    {
        await using var factory = new WebFactory(null);

        var config = await factory.CreateClient().GetFromJsonAsync<ClientConfig>("/config.json", Ct);

        config!.ApiBaseUrl.Should().BeEmpty();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/tasks")]
    [InlineData("/login")]
    public async Task ClientSideRoutes_FallBackToIndexHtml(string path)
    {
        await using var factory = new WebFactory("http://example.test:3700");

        var response = await factory.CreateClient().GetAsync(path, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
    }

    [Fact]
    public async Task Responses_CarryBasicSecurityHeaders()
    {
        await using var factory = new WebFactory("http://example.test:3700");

        var response = await factory.CreateClient().GetAsync("/", Ct);

        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        response.Headers.GetValues("Referrer-Policy").Should().Equal("no-referrer");
        response.Headers.Contains("Content-Security-Policy").Should().BeTrue();
    }
}
