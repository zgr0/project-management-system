using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;
using ModelTaskStatus = project_management_system.Models.TaskStatus;
using ModelTaskPriority = project_management_system.Models.TaskPriority;
using project_management_system.DTOs.Requests.Task;
using project_management_system.DTOs.Responses.Task;
using project_management_system.DTOs.Responses.Comment;
using project_management_system.DTOs.Responses.TimeLog;
using project_management_system.Services;
using System.Security.Claims;

namespace project_management_system.Endpoints
{
    public class TaskEndpoints
    {
        public static void MapTaskEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/tasks").WithTags("Tasks").RequireAuthorization();

            group.MapPost("/", async (CreateTaskRequest request, ClaimsPrincipal claimUser, AppDbContext db, IEmailNotificationService emailService) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var userRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (userRole != RoleEnum.Admin && userRole != RoleEnum.ProjectManager && userRole != RoleEnum.TeamMember)
                    return Results.Forbid();

                if (string.IsNullOrWhiteSpace(request.Title))
                    return Results.BadRequest(new { message = "Görev başlığı zorunludur." });

                var projectExists = await db.Projects.AnyAsync(p => p.Id == request.ProjectId && !p.IsDeleted);
                if (!projectExists)
                    return Results.BadRequest(new { message = "Geçersiz proje." });

                if (request.AssignedToUserId.HasValue)
                {
                    var assigneeExists = await db.Users.AnyAsync(u => u.Id == request.AssignedToUserId && !u.IsDeleted);
                    if (!assigneeExists)
                        return Results.BadRequest(new { message = "Atanan kullanıcı geçersiz." });
                }

                var task = new TaskModel
                {
                    Title = request.Title,
                    Description = request.Description,
                    ProjectId = request.ProjectId,
                    AssignedToUserId = request.AssignedToUserId,
                    CreatedByUserId = callerId,
                    Status = request.Status,
                    Priority = request.Priority,
                    DueDate = request.DueDate.HasValue ? DateTime.SpecifyKind(request.DueDate.Value, DateTimeKind.Utc) : null,
                    EstimatedHours = request.EstimatedHours,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                db.Tasks.Add(task);
                await db.SaveChangesAsync();

                if (task.AssignedToUserId.HasValue)
                    await emailService.NotifyTaskAssignedAsync(task.Id);

                return Results.Created($"/api/tasks/{task.Id}", new
                {
                    task.Id, task.Title, task.ProjectId,
                    Status = task.Status.ToString(),
                    Priority = task.Priority.ToString(),
                    task.CreatedAt
                });
            }).WithName("CreateTask");

            group.MapGet("/", async (AppDbContext db, string? projectId = null, string? status = null, string? priority = null, int? assignedToUserId = null, int page = 1, int pageSize = 10, string? title = null) =>
            {
                var query = db.Tasks
                    .Where(t => !t.IsDeleted)
                    .AsQueryable();

                if (int.TryParse(projectId, out var pid))
                    query = query.Where(t => t.ProjectId == pid);

                if (!string.IsNullOrEmpty(status) && Enum.TryParse<ModelTaskStatus>(status, ignoreCase: true, out var parsedStatus))
                    query = query.Where(t => t.Status == parsedStatus);

                if (!string.IsNullOrEmpty(priority) && Enum.TryParse<ModelTaskPriority>(priority, ignoreCase: true, out var parsedPriority))
                    query = query.Where(t => t.Priority == parsedPriority);

                if (assignedToUserId.HasValue)
                    query = query.Where(t => t.AssignedToUserId == assignedToUserId.Value);

                if (!string.IsNullOrEmpty(title))
                    query = query.Where(t => EF.Functions.ILike(t.Title, $"%{title}%"));

                var total = await query.CountAsync();
                var items = await query
                    .OrderByDescending(t => t.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(t => new TaskResponse(t.Id, t.Title, t.Description, t.ProjectId, t.AssignedToUserId, t.CreatedByUserId, t.Status.ToString(), t.Priority.ToString(), t.DueDate, t.EstimatedHours, t.CreatedAt))
                    .ToListAsync();

                return Results.Ok(new { items, totalCount = total, page, pageSize });
            }).WithName("GetTasks");

            group.MapGet("/stats", async (AppDbContext db) =>
            {
                var counts = await db.Tasks
                    .Where(t => !t.IsDeleted)
                    .GroupBy(t => t.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToListAsync();

                var map = counts.ToDictionary(x => x.Status, x => x.Count);
                return Results.Ok(new
                {
                    todo       = map.GetValueOrDefault(ModelTaskStatus.Todo, 0),
                    inProgress = map.GetValueOrDefault(ModelTaskStatus.InProgress, 0),
                    inReview   = map.GetValueOrDefault(ModelTaskStatus.InReview, 0),
                    done       = map.GetValueOrDefault(ModelTaskStatus.Done, 0),
                });
            }).WithName("GetTaskStats");

            group.MapGet("/{id}", async (int id, AppDbContext db) =>
            {
                var task = await db.Tasks
                    .Include(t => t.Project)
                    .Include(t => t.AssignedToUser)
                    .Include(t => t.CreatedByUser)
                    .Where(t => t.Id == id && !t.IsDeleted)
                    .FirstOrDefaultAsync();
                if (task == null) return Results.NotFound(new { message = "Task not found." });
                return Results.Ok(new TaskDetailResponse(
                    task.Id, task.Title, task.Description, task.ProjectId, task.Project.Name,
                    task.AssignedToUserId,
                    task.AssignedToUser != null ? task.AssignedToUser.FirstName + " " + task.AssignedToUser.LastName : null,
                    task.AssignedToUser?.Email,
                    task.CreatedByUserId,
                    task.CreatedByUser.FirstName + " " + task.CreatedByUser.LastName,
                    task.CreatedByUser.Email,
                    task.Status.ToString(), task.Priority.ToString(),
                    task.DueDate, task.EstimatedHours, task.CreatedAt, task.UpdatedAt, task.CompletedAt
                ));
            }).WithName("GetTaskById");

            group.MapPut("/{id}", async (int id, UpdateTaskRequest req, ClaimsPrincipal claimUser, AppDbContext db, IEmailNotificationService emailService) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (string.IsNullOrWhiteSpace(req.Title))
                    return Results.BadRequest(new { message = "Title is required." });

                var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
                if (task == null)
                    return Results.NotFound(new { message = "Task not found." });

                var callerRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (callerRole == RoleEnum.Viewer)
                    return Results.Json(new { message = "Access denied. Viewers are not allowed to update tasks." }, statusCode: 403);

                bool authorized = await AuthHelper.IsProjectMemberOrOwner(db, task.ProjectId, callerId)
                                  || await AuthHelper.IsAdmin(db, callerId);
                if (!authorized)
                    return Results.Json(new { message = "Access denied. Must be a project member, owner, or Admin to edit tasks." }, statusCode: 403);

                if (req.AssignedToUserId.HasValue)
                {
                    var assigneeExists = await db.Users.AnyAsync(u => u.Id == req.AssignedToUserId && !u.IsDeleted);
                    if (!assigneeExists)
                        return Results.BadRequest(new { message = "Assigned user not found." });
                }

                var prevStatus     = task.Status;
                var prevAssigneeId = task.AssignedToUserId;

                task.Title = req.Title;
                task.Description = req.Description;
                task.Priority = req.Priority;
                task.Status = req.Status;
                task.DueDate = req.DueDate.HasValue ? DateTime.SpecifyKind(req.DueDate.Value, DateTimeKind.Utc) : null;
                task.EstimatedHours = req.EstimatedHours;
                task.AssignedToUserId = req.AssignedToUserId;
                task.UpdatedAt = DateTime.UtcNow;
                if (req.Status == ModelTaskStatus.Done && task.CompletedAt == null)
                    task.CompletedAt = DateTime.UtcNow;
                else if (req.Status != ModelTaskStatus.Done)
                    task.CompletedAt = null;

                if (prevStatus != req.Status)
                {
                    db.TaskHistories.Add(new TaskHistoriesModel
                    {
                        TaskId = task.Id,
                        ChangedByUserId = callerId,
                        ChangeType = TaskChangeType.StatusChanged,
                        OldValue = prevStatus.ToString(),
                        NewValue = req.Status.ToString(),
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await SyncProjectStatus(task.ProjectId, task.Id, req.Status, db);
                await db.SaveChangesAsync();

                if (prevStatus != req.Status)
                    await emailService.NotifyTaskStatusChangedAsync(task.Id, prevStatus.ToString(), req.Status.ToString());

                if (req.AssignedToUserId.HasValue && req.AssignedToUserId != prevAssigneeId)
                    await emailService.NotifyTaskAssignedAsync(task.Id);

                return Results.Ok(new { task.Id, task.Title, Status = task.Status.ToString(), Priority = task.Priority.ToString(), task.UpdatedAt });
            }).WithName("UpdateTask");

            group.MapGet("/{id}/comments", async (int id, AppDbContext db) =>
            {
                var comments = await db.Comments
                    .Include(c => c.User)
                    .Where(c => c.TaskId == id && !c.IsDeleted)
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new CommentResponse(c.Id, c.Content, c.UserId, c.User.FirstName + " " + c.User.LastName, c.User.Email, c.CreatedAt))
                    .ToListAsync();
                return Results.Ok(comments);
            }).WithName("GetTaskComments");

            group.MapPost("/{id}/comments", async (int id, CreateCommentRequest req, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (string.IsNullOrWhiteSpace(req.Content))
                    return Results.BadRequest(new { message = "Comment content is required." });

                var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
                if (task == null) return Results.NotFound(new { message = "Task not found." });

                var callerRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (callerRole == RoleEnum.Viewer)
                    return Results.Json(new { message = "Access denied. Viewers are not allowed to comment." }, statusCode: 403);

                bool authorized = await AuthHelper.IsProjectMemberOrOwner(db, task.ProjectId, callerId);
                if (!authorized)
                    return Results.Json(new { message = "Access denied. Must be a project member or owner to comment." }, statusCode: 403);

                var comment = new CommentModel
                {
                    Content = req.Content,
                    TaskId = id,
                    UserId = callerId,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };
                db.Comments.Add(comment);
                await db.SaveChangesAsync();
                return Results.Created($"/api/tasks/{id}/comments/{comment.Id}",
                    new { comment.Id, comment.Content, comment.CreatedAt });
            }).WithName("CreateTaskComment");

            group.MapGet("/{id}/attachments", async (int id, AppDbContext db) =>
                await AttachmentEndpoints.ListAsync(db, taskId: id, projectId: null))
                .WithName("GetTaskAttachments");

            group.MapPost("/{id}/attachments", async (int id, IFormFile? file, ClaimsPrincipal claimUser, AppDbContext db, IFileStorageService storage) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);

                var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
                if (task == null) return Results.NotFound(new { message = "Task not found." });

                var callerRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (callerRole == RoleEnum.Viewer)
                    return Results.Json(new { message = "Access denied. Viewers are not allowed to upload files." }, statusCode: 403);

                bool authorized = await AuthHelper.IsProjectMemberOrOwner(db, task.ProjectId, callerId);
                if (!authorized)
                    return Results.Json(new { message = "Access denied. Must be a project member or owner to upload files." }, statusCode: 403);

                return await AttachmentEndpoints.UploadAsync(db, storage, file, callerId, taskId: id, projectId: null,
                    createdLocationPrefix: "/api/attachments");
            }).DisableAntiforgery()
              .WithMetadata(new Microsoft.AspNetCore.Mvc.DisableRequestSizeLimitAttribute())
              .WithName("CreateTaskAttachment");

            group.MapGet("/{id}/timelogs", async (int id, AppDbContext db) =>
            {
                var logs = await db.TaskTimeLogs
                    .Include(l => l.User)
                    .Where(l => l.TaskId == id)
                    .OrderByDescending(l => l.WorkDate)
                    .Select(l => new TimeLogResponse(l.Id, l.Hours, l.Description, l.WorkDate, l.UserId, l.User.FirstName + " " + l.User.LastName, l.CreatedAt))
                    .ToListAsync();
                return Results.Ok(logs);
            }).WithName("GetTaskTimeLogs");

            group.MapPost("/{id}/timelogs", async (int id, CreateTimeLogRequest req, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (req.Hours <= 0)
                    return Results.BadRequest(new { message = "Hours must be positive." });

                var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
                if (task == null) return Results.NotFound(new { message = "Task not found." });

                var callerRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (callerRole == RoleEnum.Viewer)
                    return Results.Json(new { message = "Access denied. Viewers are not allowed to time log." }, statusCode: 403);

                bool authorized = await AuthHelper.IsProjectMemberOrOwner(db, task.ProjectId, callerId);
                if (!authorized)
                    return Results.Json(new { message = "Access denied. Must be a project member or owner to log time." }, statusCode: 403);

                var log = new TaskTimeLogModel
                {
                    TaskId = id,
                    UserId = callerId,
                    Hours = req.Hours,
                    Description = req.Description,
                    WorkDate = DateTime.SpecifyKind(req.WorkDate, DateTimeKind.Utc),
                    CreatedAt = DateTime.UtcNow
                };
                db.TaskTimeLogs.Add(log);
                await db.SaveChangesAsync();
                return Results.Created($"/api/tasks/{id}/timelogs/{log.Id}",
                    new { log.Id, log.Hours, log.WorkDate, log.CreatedAt });
            }).WithName("CreateTaskTimeLog");

            group.MapPatch("/{id}/status", async (int id, UpdateTaskStatusRequest request, ClaimsPrincipal claimUser, AppDbContext db, IEmailNotificationService emailService) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var role = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (role != RoleEnum.Admin && role != RoleEnum.ProjectManager && role != RoleEnum.TeamMember)
                    return Results.Forbid();

                var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
                if (task == null)
                    return Results.NotFound(new { message = "Görev bulunamadı." });

                var oldStatus = task.Status;
                task.Status = request.Status;
                task.UpdatedAt = DateTime.UtcNow;
                if (request.Status == ModelTaskStatus.Done)
                    task.CompletedAt = DateTime.UtcNow;

                if (oldStatus != request.Status)
                {
                    db.TaskHistories.Add(new TaskHistoriesModel
                    {
                        TaskId = task.Id,
                        ChangedByUserId = callerId,
                        ChangeType = TaskChangeType.StatusChanged,
                        OldValue = oldStatus.ToString(),
                        NewValue = request.Status.ToString(),
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await SyncProjectStatus(task.ProjectId, task.Id, request.Status, db);
                await db.SaveChangesAsync();

                if (oldStatus != request.Status)
                    await emailService.NotifyTaskStatusChangedAsync(task.Id, oldStatus.ToString(), request.Status.ToString());

                return Results.Ok(new { task.Id, Status = task.Status.ToString(), task.UpdatedAt });
            }).WithName("UpdateTaskStatus");

            group.MapDelete("/{id}", async (int id, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var callerRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (callerRole == RoleEnum.Viewer)
                    return Results.Json(new { message = "Access denied. Viewers are not allowed to delete tasks." }, statusCode: 403);

                var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
                if (task == null)
                    return Results.NotFound(new { message = "Task not found." });

                bool canDelete = await AuthHelper.IsProjectMemberOrOwner(db, task.ProjectId, callerId)
                                 || await AuthHelper.IsAdmin(db, callerId);
                if (!canDelete)
                    return Results.Json(new { message = "Access denied. Must be a project member, owner, or Admin to delete tasks." }, statusCode: 403);

                task.IsDeleted = true;
                task.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Task deleted." });
            }).WithName("DeleteTask");
        }

        private static async System.Threading.Tasks.Task SyncProjectStatus(
            int projectId, int changedTaskId, ModelTaskStatus newStatus, AppDbContext db)
        {
            var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == projectId && !p.IsDeleted);
            if (project == null) return;

            // Query all other tasks from DB; substitute the changed task's new in-memory status
            var otherStatuses = await db.Tasks
                .Where(t => t.ProjectId == projectId && !t.IsDeleted && t.Id != changedTaskId)
                .Select(t => t.Status)
                .ToListAsync();

            otherStatuses.Add(newStatus);

            if (!otherStatuses.Any()) return;

            var allDone = otherStatuses.All(s => s == ModelTaskStatus.Done);

            if (allDone && project.Status != ProjectStatus.Completed)
            {
                project.Status = ProjectStatus.Completed;
                project.UpdatedAt = DateTime.UtcNow;
            }
            else if (!allDone && project.Status == ProjectStatus.Completed)
            {
                project.Status = ProjectStatus.Active;
                project.UpdatedAt = DateTime.UtcNow;
            }
        }
    }
}
