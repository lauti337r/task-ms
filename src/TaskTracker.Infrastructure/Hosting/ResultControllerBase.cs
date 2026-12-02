using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Common;

namespace TaskTracker.Infrastructure.Hosting;

/// <summary>Turns a failed <see cref="Result"/> into an RFC 9457 ProblemDetails response.</summary>
public abstract class ResultControllerBase : ControllerBase
{
    protected ActionResult Failure(Result result) => throw new NotImplementedException();
}
