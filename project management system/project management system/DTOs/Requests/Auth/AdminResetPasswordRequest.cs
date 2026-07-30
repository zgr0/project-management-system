namespace project_management_system.DTOs.Requests.Auth
{
    public record AdminResetPasswordRequest(int RequesterId, string NewPassword);
}
