using ModelTaskStatus = project_management_system.Models.TaskStatus;

namespace project_management_system.DTOs.Requests.Task
{
    public record UpdateTaskStatusRequest(ModelTaskStatus Status);
}
