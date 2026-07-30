using project_management_system.Models;

namespace project_management_system.DTOs.Requests.Project
{
    public record AddProjectMemberRequest(
        int UserId, 
        ProjectMemberRole Role, 
        int RequesterId);
}
