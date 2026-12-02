namespace TaskTracker.Application.Common;

/// <summary>Collects field errors from the domain's Check methods (null means valid).</summary>
public sealed class ValidationErrors
{
    private readonly Dictionary<string, string[]> _errors = [];

    public bool Any => _errors.Count > 0;

    public ValidationErrors Add(string field, string? error)
    {
        if (error is not null)
        {
            _errors[field] = [error];
        }

        return this;
    }

    public IReadOnlyDictionary<string, string[]> ToDictionary() => _errors;
}
