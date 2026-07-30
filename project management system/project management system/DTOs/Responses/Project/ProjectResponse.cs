namespace project_management_system.DTOs.Responses.Project
{
    public record ProjectResponse(
        int Id,
        string Name,
        string? Description,
        DateTime StartDate,
        DateTime? EndDate,
        string Status,
        int OwnerId,
        bool IsArchived,
        DateTime CreatedAt
    );
}
