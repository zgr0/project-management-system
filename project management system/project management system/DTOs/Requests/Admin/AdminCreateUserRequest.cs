using project_management_system.Models;

namespace project_management_system.DTOs.Requests.Admin
{
    public record AdminCreateUserRequest(
        string FirstName,
        string LastName,
        string Email,
        string Password,
        RoleEnum Role,
        string? Department
    );
}
