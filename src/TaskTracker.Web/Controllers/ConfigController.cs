using Microsoft.AspNetCore.Mvc;

namespace TaskTracker.Web.Controllers;

/// <summary>
/// Runtime configuration for the Angular app, so one image works on any host:
/// docker-compose sets ApiBaseUrl to http://${PUBLIC_HOST}:3700 (DECISIONS.md D19).
/// </summary>
[ApiController]
public sealed class ConfigController(IConfiguration configuration) : ControllerBase
{
    [HttpGet("/config.json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<ClientConfig> Get() => new ClientConfig(configuration["ApiBaseUrl"] ?? "");
}

/// <summary>Runtime settings for the Angular app.</summary>
/// <param name="ApiBaseUrl">Origin of the API gateway; empty means same origin (ng serve proxy).</param>
public sealed record ClientConfig(string ApiBaseUrl);
