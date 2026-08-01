namespace project_management_system.DTOs.Responses.Auth
{
    public record LoginResponse(
        int UserId,
        string FirstName,
        string LastName,
        string Email,
        string Role,
        string Token
    );
}
