namespace project_management_system.DTOs.Responses.TimeLog
{
    public record TimeLogResponse(
        int Id,
        decimal Hours,
        string? Description,
        DateTime WorkDate,
        int UserId,
        string UserName,
        DateTime CreatedAt
    );
}
