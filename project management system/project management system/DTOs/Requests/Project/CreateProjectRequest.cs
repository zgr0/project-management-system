using project_management_system.Models;

namespace project_management_system.DTOs.Requests.Project
{
    public record CreateProjectRequest(
        string Name,
        string? Description,
        DateTime StartDate,
        DateTime? EndDate,
        ProjectStatus Status,
        int OwnerId,
        int RequesterId
    );
}
