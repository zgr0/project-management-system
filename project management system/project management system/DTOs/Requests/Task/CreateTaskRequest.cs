using ModelTaskStatus = project_management_system.Models.TaskStatus;
using ModelTaskPriority = project_management_system.Models.TaskPriority;

namespace project_management_system.DTOs.Requests.Task
{
    public record CreateTaskRequest(
        string Title,
        string? Description,
        int ProjectId,
        int? AssignedToUserId,
        int CreatedByUserId,
        ModelTaskStatus Status,
        ModelTaskPriority Priority,
        DateTime? DueDate,
        decimal? EstimatedHours,
        int RequesterId
    );
}
