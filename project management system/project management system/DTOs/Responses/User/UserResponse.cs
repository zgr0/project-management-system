namespace project_management_system.DTOs.Responses.User
{
    public record UserResponse(
        int Id,
        string FirstName,
        string LastName,
        string Email,
        string Role,
        string? Department,
        bool IsActive
    );
}
