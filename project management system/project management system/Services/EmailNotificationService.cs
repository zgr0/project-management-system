using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using ModelTaskStatus = project_management_system.Models.TaskStatus;

namespace project_management_system.Services
{
    public class EmailNotificationService : IEmailNotificationService
    {
        private readonly AppDbContext _db;
        private readonly IEmailSender _sender;
        private readonly ILogger<EmailNotificationService> _logger;

        public EmailNotificationService(AppDbContext db, IEmailSender sender, ILogger<EmailNotificationService> logger)
        {
            _db     = db;
            _sender = sender;
            _logger = logger;
        }

        public async Task NotifyTaskAssignedAsync(int taskId)
        {
            var task = await _db.Tasks
                .Include(t => t.AssignedToUser)
                .Include(t => t.CreatedByUser)
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == taskId && !t.IsDeleted);

            if (task?.AssignedToUser == null) return;

            var subject = $"[{task.Project.Name}] Task assigned: {task.Title}";
            var body = $"""
                <p>Hi {task.AssignedToUser.FirstName},</p>
                <p>You have been assigned a task in <strong>{task.Project.Name}</strong>.</p>
                <table cellpadding="6" style="border-collapse:collapse">
                  <tr><td><strong>Task</strong></td><td>{task.Title}</td></tr>
                  <tr><td><strong>Priority</strong></td><td>{task.Priority}</td></tr>
                  <tr><td><strong>Status</strong></td><td>{task.Status}</td></tr>
                  {(task.DueDate.HasValue ? $"<tr><td><strong>Due</strong></td><td>{task.DueDate.Value:yyyy-MM-dd}</td></tr>" : "")}
                  <tr><td><strong>Assigned by</strong></td><td>{task.CreatedByUser.FirstName} {task.CreatedByUser.LastName}</td></tr>
                </table>
                {(task.Description != null ? $"<p><strong>Description:</strong><br/>{task.Description}</p>" : "")}
                """;

            await TrySendAsync(task.AssignedToUser.Email, subject, body);
        }

        public async Task NotifyTaskStatusChangedAsync(int taskId, string oldStatus, string newStatus)
        {
            var task = await _db.Tasks
                .Include(t => t.AssignedToUser)
                .Include(t => t.CreatedByUser)
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == taskId && !t.IsDeleted);

            if (task == null) return;

            var subject = $"[{task.Project.Name}] Status changed: {task.Title}";
            var body = $"""
                <p>Status updated in <strong>{task.Project.Name}</strong>.</p>
                <table cellpadding="6" style="border-collapse:collapse">
                  <tr><td><strong>Task</strong></td><td>{task.Title}</td></tr>
                  <tr><td><strong>Old status</strong></td><td>{oldStatus}</td></tr>
                  <tr><td><strong>New status</strong></td><td>{newStatus}</td></tr>
                </table>
                """;

            var recipients = new HashSet<string> { task.CreatedByUser.Email };
            if (task.AssignedToUser != null)
                recipients.Add(task.AssignedToUser.Email);

            foreach (var email in recipients)
                await TrySendAsync(email, subject, body);
        }

        public async Task NotifyAddedToProjectAsync(int projectId, int userId)
        {
            var project = await _db.Projects
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == projectId && !p.IsDeleted);

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted);

            if (project == null || user == null) return;

            var subject = $"You have been added to project: {project.Name}";
            var body = $"""
                <p>Hi {user.FirstName},</p>
                <p>You have been added to <strong>{project.Name}</strong>.</p>
                <table cellpadding="6" style="border-collapse:collapse">
                  <tr><td><strong>Project</strong></td><td>{project.Name}</td></tr>
                  {(project.Description != null ? $"<tr><td><strong>Description</strong></td><td>{project.Description}</td></tr>" : "")}
                  <tr><td><strong>Owner</strong></td><td>{project.Owner.FirstName} {project.Owner.LastName}</td></tr>
                  <tr><td><strong>Start date</strong></td><td>{project.StartDate:yyyy-MM-dd}</td></tr>
                  {(project.EndDate.HasValue ? $"<tr><td><strong>End date</strong></td><td>{project.EndDate.Value:yyyy-MM-dd}</td></tr>" : "")}
                </table>
                """;

            await TrySendAsync(user.Email, subject, body);
        }

        public async Task SendDueDateRemindersAsync()
        {
            var now    = DateTime.UtcNow;
            var window = now.AddHours(24);

            var tasks = await _db.Tasks
                .Include(t => t.AssignedToUser)
                .Include(t => t.Project)
                .Where(t => !t.IsDeleted
                    && t.AssignedToUserId != null
                    && t.DueDate.HasValue
                    && t.DueDate.Value > now
                    && t.DueDate.Value <= window
                    && t.Status != ModelTaskStatus.Done)
                .ToListAsync();

            _logger.LogInformation("Due-date reminder: {Count} task(s) due within 24h", tasks.Count);

            foreach (var task in tasks)
            {
                if (task.AssignedToUser == null) continue;
                var hoursLeft = (int)(task.DueDate!.Value - now).TotalHours;
                var subject   = $"[{task.Project.Name}] Due in {hoursLeft}h: {task.Title}";
                var body = $"""
                    <p>Hi {task.AssignedToUser.FirstName},</p>
                    <p>Reminder: a task assigned to you is due in <strong>{hoursLeft} hour(s)</strong>.</p>
                    <table cellpadding="6" style="border-collapse:collapse">
                      <tr><td><strong>Task</strong></td><td>{task.Title}</td></tr>
                      <tr><td><strong>Project</strong></td><td>{task.Project.Name}</td></tr>
                      <tr><td><strong>Due</strong></td><td>{task.DueDate.Value:yyyy-MM-dd HH:mm} UTC</td></tr>
                      <tr><td><strong>Status</strong></td><td>{task.Status}</td></tr>
                      <tr><td><strong>Priority</strong></td><td>{task.Priority}</td></tr>
                    </table>
                    """;
                await TrySendAsync(task.AssignedToUser.Email, subject, body);
            }
        }

        /// <summary>
        /// Email is non-critical: a failed send must never break the originating request.
        /// Logged as a warning — the exception message names the SMTP endpoint that failed.
        /// </summary>
        private async Task TrySendAsync(string to, string subject, string body)
        {
            try
            {
                await _sender.SendAsync(to, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "NOTIFICATION NOT DELIVERED → {To} | {Subject} | {Reason} " +
                    "(request itself succeeded; email is non-critical)",
                    to, subject, ex.Message);
            }
        }
    }
}
