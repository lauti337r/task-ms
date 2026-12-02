using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Common;

namespace TaskTracker.Infrastructure.Hosting;

/// <summary>Turns a failed <see cref="Result"/> into an RFC 9457 ProblemDetails response.</summary>
public abstract class ResultControllerBase : ControllerBase
{
    protected ActionResult Failure(Result result) => result.Status switch
    {
        ResultStatus.Invalid => Problem(new ValidationProblemDetails(ToMutable(result.Errors))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
        }),
        ResultStatus.Conflict => Problem(new ValidationProblemDetails(ToMutable(result.Errors))
        {
            Status = StatusCodes.Status409Conflict,
            Title = "The request conflicts with existing data.",
        }),
        ResultStatus.NotFound => Problem(new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Not found.",
        }),
        ResultStatus.Unauthorized => Problem(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid credentials.",
        }),
        _ => throw new InvalidOperationException($"{result.Status} is not a failure."),
    };

    private ObjectResult Problem(ProblemDetails problem)
    {
        problem.Type = $"https://httpstatuses.io/{problem.Status}";
        problem.Instance = HttpContext?.Request.Path;
        return new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { "application/problem+json" },
        };
    }

    private static Dictionary<string, string[]> ToMutable(IReadOnlyDictionary<string, string[]> errors) =>
        errors.ToDictionary(e => e.Key, e => e.Value);
}
