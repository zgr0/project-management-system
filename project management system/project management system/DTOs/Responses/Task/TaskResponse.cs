namespace project_management_system.DTOs.Responses.Task
{
    public record TaskResponse(
        int Id,
        string Title,
        string? Description,
        int ProjectId,
        int? AssignedToUserId,
        int CreatedByUserId,
        string Status,
        string Priority,
        DateTime? DueDate,
        decimal? EstimatedHours,
        DateTime CreatedAt
    );
}
