namespace TaskTracker.Domain.Tasks;

/// <summary>A task owned by exactly one user.</summary>
public sealed record TaskItem(
    Guid Id,
    Guid UserId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateOnly? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
