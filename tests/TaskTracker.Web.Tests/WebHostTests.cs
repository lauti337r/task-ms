using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskTracker.Web.Controllers;

namespace TaskTracker.Web.Tests;

public class WebHostTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class WebFactory(string? apiBaseUrl, string? webRoot = null) : WebApplicationFactory<ConfigController>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            if (apiBaseUrl is not null)
            {
                builder.UseSetting("ApiBaseUrl", apiBaseUrl);
            }

            if (webRoot is not null)
            {
                builder.UseWebRoot(webRoot);
            }
        }
    }

    /// <summary>A wwwroot shaped like the Angular build: hashed bundles plus index.html.</summary>
    private static string AngularLikeWebRoot()
    {
        var root = Directory.CreateTempSubdirectory("tasktracker-wwwroot-").FullName;
        File.WriteAllText(Path.Combine(root, "index.html"), "<!doctype html><title>t</title>");
        File.WriteAllText(Path.Combine(root, "main-RAPV7PHV.js"), "1");
        File.WriteAllText(Path.Combine(root, "chunk-DpxP_r0B.js"), "2");
        File.WriteAllText(Path.Combine(root, "favicon.ico"), "3");
        return root;
    }

    [Theory]
    [InlineData("/main-RAPV7PHV.js")]
    [InlineData("/chunk-DpxP_r0B.js")]
    public async Task HashedBundles_AreCachedForAYear(string path)
    {
        await using var factory = new WebFactory(null, AngularLikeWebRoot());

        var response = await factory.CreateClient().GetAsync(path, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=31536000, immutable",
            "the content hash in the name changes whenever the file does");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/tasks")]
    [InlineData("/favicon.ico")]
    public async Task UnhashedFiles_AreRevalidated(string path)
    {
        await using var factory = new WebFactory(null, AngularLikeWebRoot());

        var response = await factory.CreateClient().GetAsync(path, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoCache.Should().BeTrue("index.html must point at the latest bundle names");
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
