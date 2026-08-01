namespace project_management_system.DTOs.Requests.Auth
{
    public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
}
