using project_management_system.Models;

namespace project_management_system.DTOs.Requests.Auth
{
    public record RegisterRequest(string FirstName, string LastName, string Email, string Password, string? Department = null);
}
