namespace TaskTracker.Domain.Tasks;

/// <summary>
/// Business rules for a task's fields. Each Check method returns an error
/// message, or null when the value is valid.
/// </summary>
public static class TaskRules
{
    public const int TitleMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public static string? CheckTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Title is required.";
        }

        return title.Trim().Length > TitleMaxLength
            ? $"Title must be at most {TitleMaxLength} characters."
            : null;
    }

    public static string? CheckDescription(string? description) =>
        description?.Trim().Length > DescriptionMaxLength
            ? $"Description must be at most {DescriptionMaxLength} characters."
            : null;

    public static string? CheckDueDate(DateOnly? dueDate, DateOnly today) =>
        dueDate < today ? "Due date cannot be in the past." : null;

    /// <summary>Only the three defined statuses exist; a missing one is fine unless required.</summary>
    public static string? CheckStatus(TaskItemStatus? status, bool required) => status switch
    {
        null => required ? "Status is required." : null,
        { } value when !Enum.IsDefined(value) => "Status must be Todo, InProgress or Done.",
        _ => null,
    };

    public static string NormalizeTitle(string title) => title.Trim();

    public static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
