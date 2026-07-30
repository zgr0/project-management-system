namespace project_management_system.DTOs.Requests.Auth
{
    public record ChangePasswordRequest(int UserId, string CurrentPassword, string NewPassword);
}
