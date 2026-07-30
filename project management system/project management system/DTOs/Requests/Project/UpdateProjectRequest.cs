using project_management_system.Models;

namespace project_management_system.DTOs.Requests.Project
{
    public record UpdateProjectRequest(int RequesterId, string Name, string? Description, DateTime StartDate, DateTime? EndDate, ProjectStatus Status);
}
