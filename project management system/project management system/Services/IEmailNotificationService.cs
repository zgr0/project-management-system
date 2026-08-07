namespace project_management_system.Services
{
    public interface IEmailNotificationService
    {
        Task NotifyTaskAssignedAsync(int taskId);
        Task NotifyTaskStatusChangedAsync(int taskId, string oldStatus, string newStatus);
        Task NotifyAddedToProjectAsync(int projectId, int userId);
        Task SendDueDateRemindersAsync();
    }
}
