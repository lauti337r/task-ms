using Microsoft.AspNetCore.Mvc;

namespace TaskTracker.Web.Controllers;

[ApiController]
public sealed class ConfigController : ControllerBase
{
    [HttpGet("/config.json")]
    public ActionResult<ClientConfig> Get() => throw new NotImplementedException();
}

/// <summary>Runtime settings for the Angular app.</summary>
public sealed record ClientConfig(string ApiBaseUrl);
