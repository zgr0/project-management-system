namespace project_management_system.DTOs.Responses.Project
{
    public record ProjectDetailResponse(
        int Id,
        string Name,
        string? Description,
        DateTime StartDate,
        DateTime? EndDate,
        string Status,
        int OwnerId,
        string OwnerName,
        string OwnerEmail,
        bool IsArchived,
        DateTime? ArchivedAt,
        DateTime CreatedAt,
        DateTime? UpdatedAt
    );
}
