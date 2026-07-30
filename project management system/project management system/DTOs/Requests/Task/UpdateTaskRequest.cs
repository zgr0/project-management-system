using ModelTaskStatus = project_management_system.Models.TaskStatus;
using ModelTaskPriority = project_management_system.Models.TaskPriority;

namespace project_management_system.DTOs.Requests.Task
{
    public record UpdateTaskRequest(int RequesterId, string Title, string? Description, ModelTaskPriority Priority, ModelTaskStatus Status, DateTime? DueDate, decimal? EstimatedHours, int? AssignedToUserId);
}
