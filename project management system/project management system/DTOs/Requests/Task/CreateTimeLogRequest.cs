namespace project_management_system.DTOs.Requests.Task
{
    public record CreateTimeLogRequest(decimal Hours, string? Description, DateTime WorkDate);
}
