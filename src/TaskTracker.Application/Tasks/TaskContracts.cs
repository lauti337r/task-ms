using System.ComponentModel.DataAnnotations;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tasks;

// The DataAnnotations give a first, shape-level check at the API boundary
// ([ApiController] returns 400 automatically). TaskService re-checks the
// business rules, so the service is safe to call from anywhere.

public sealed class CreateTaskRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(TaskRules.TitleMaxLength, ErrorMessage = "Title must be at most {1} characters.")]
    public string? Title { get; init; }

    [MaxLength(TaskRules.DescriptionMaxLength, ErrorMessage = "Description must be at most {1} characters.")]
    public string? Description { get; init; }

    /// <summary>Defaults to Todo when omitted.</summary>
    public TaskItemStatus? Status { get; init; }

    public DateOnly? DueDate { get; init; }
}

public sealed class UpdateTaskRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(TaskRules.TitleMaxLength, ErrorMessage = "Title must be at most {1} characters.")]
    public string? Title { get; init; }

    [MaxLength(TaskRules.DescriptionMaxLength, ErrorMessage = "Description must be at most {1} characters.")]
    public string? Description { get; init; }

    [Required(ErrorMessage = "Status is required.")]
    public TaskItemStatus? Status { get; init; }

    public DateOnly? DueDate { get; init; }

    /// <summary>
    /// The task's updatedAt as the client last saw it. When given and the task
    /// has changed since, the update is refused with 409 instead of silently
    /// overwriting the other change.
    /// </summary>
    public DateTimeOffset? UpdatedAt { get; init; }
}

public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateOnly? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static TaskResponse From(TaskItem task) =>
        new(task.Id, task.Title, task.Description, task.Status, task.DueDate, task.CreatedAt, task.UpdatedAt);
}
