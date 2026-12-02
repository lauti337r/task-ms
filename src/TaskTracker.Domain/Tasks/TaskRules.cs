namespace TaskTracker.Domain.Tasks;

public static class TaskRules
{
    public const int TitleMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public static string? CheckTitle(string? title) => throw new NotImplementedException();

    public static string? CheckDescription(string? description) => throw new NotImplementedException();

    public static string? CheckDueDate(DateOnly? dueDate, DateOnly today) => throw new NotImplementedException();

    public static string NormalizeTitle(string title) => throw new NotImplementedException();

    public static string? NormalizeDescription(string? description) => throw new NotImplementedException();
}
