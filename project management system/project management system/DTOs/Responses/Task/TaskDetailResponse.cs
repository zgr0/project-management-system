namespace project_management_system.DTOs.Responses.Task
{
    public record TaskDetailResponse(
        int Id,
        string Title,
        string? Description,
        int ProjectId,
        string ProjectName,
        int? AssignedToUserId,
        string? AssignedToUserName,
        string? AssignedToUserEmail,
        int CreatedByUserId,
        string CreatedByUserName,
        string CreatedByUserEmail,
        string Status,
        string Priority,
        DateTime? DueDate,
        decimal? EstimatedHours,
        DateTime CreatedAt,
        DateTime? UpdatedAt,
        DateTime? CompletedAt
    );
}
