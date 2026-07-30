namespace project_management_system.DTOs.Requests.Task
{
    public record CreateTimeLogRequest(int UserId, decimal Hours, string? Description, DateTime WorkDate);
}
