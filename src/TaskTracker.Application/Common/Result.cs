using System.Diagnostics.CodeAnalysis;

namespace TaskTracker.Application.Common;

public enum ResultStatus
{
    Ok,
    Invalid,
    NotFound,
    Conflict,
    Unauthorized,
}

/// <summary>
/// Explicit outcome of a use case. Expected failures (validation, not found,
/// conflict, bad credentials) are values, not exceptions. Errors are keyed
/// by the camelCase JSON field name so they map straight onto ProblemDetails.
/// </summary>
public class Result
{
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors = new Dictionary<string, string[]>();

    protected Result(ResultStatus status, IReadOnlyDictionary<string, string[]>? errors)
    {
        Status = status;
        Errors = errors ?? NoErrors;
    }

    public ResultStatus Status { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool IsSuccess => Status == ResultStatus.Ok;

    public static Result Success() => new(ResultStatus.Ok, null);

    public static Result NotFound() => new(ResultStatus.NotFound, null);
}

[SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Named factories (Result<T>.Success) are the point of the type.")]
public sealed class Result<T> : Result
{
    private Result(ResultStatus status, T? value, IReadOnlyDictionary<string, string[]>? errors)
        : base(status, errors)
    {
        Value = value;
    }

    /// <summary>Set only when <see cref="Result.IsSuccess"/> is true.</summary>
    public T? Value { get; }

    public static Result<T> Success(T value) => new(ResultStatus.Ok, value, null);

    public static Result<T> Invalid(IReadOnlyDictionary<string, string[]> errors) => new(ResultStatus.Invalid, default, errors);

    public static new Result<T> NotFound() => new(ResultStatus.NotFound, default, null);

    public static Result<T> Conflict(string field, string message) =>
        new(ResultStatus.Conflict, default, new Dictionary<string, string[]> { [field] = [message] });

    public static Result<T> Unauthorized() => new(ResultStatus.Unauthorized, default, null);
}
