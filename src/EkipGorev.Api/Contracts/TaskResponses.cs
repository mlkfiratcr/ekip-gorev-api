using EkipGorev.Api.Domain;

namespace EkipGorev.Api.Contracts;

public record TaskResponse(
    int Id,
    string Title,
    string? Description,
    int AssigneeId,
    string AssigneeName,
    TaskPriority Priority,
    DateOnly DueDate,
    TaskItemStatus Status,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    List<SubTaskResponse> SubTasks)
{
    // Assignee ve SubTasks yüklenmiş olmalıdır.
    public static TaskResponse From(TaskItem task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.AssigneeId,
        task.Assignee!.Name,
        task.Priority,
        task.DueDate,
        task.Status,
        task.CreatedAt,
        task.StartedAt,
        task.CompletedAt,
        task.SubTasks.OrderBy(s => s.Id).Select(SubTaskResponse.From).ToList());
}

public record SubTaskResponse(int Id, string Title, bool IsCompleted)
{
    public static SubTaskResponse From(SubTask subTask) => new(subTask.Id, subTask.Title, subTask.IsCompleted);
}

public record StatusChangeResponse(
    TaskItemStatus FromStatus,
    TaskItemStatus ToStatus,
    int ChangedById,
    string ChangedByName,
    DateTime ChangedAt);

public record PagedResponse<T>(List<T> Items, int Page, int PageSize, int TotalCount);
