namespace project_management_system.DTOs.Responses.Project
{
    public record ProjectMemberResponse(
        int Id,
        int UserId,
        string UserName,
        string UserEmail,
        string? UserDepartment,
        string Role,
        string ProjectRole,
        DateTime JoinedAt
    );
}
