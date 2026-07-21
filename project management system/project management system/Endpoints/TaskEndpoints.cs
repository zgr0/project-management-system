using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;
using ModelTaskStatus = project_management_system.Models.TaskStatus;
using ModelTaskPriority = project_management_system.Models.TaskPriority;

namespace project_management_system.Endpoints
{
    public record CreateTaskRequest(
        string Title,
        string? Description,
        int ProjectId,
        int? AssignedToUserId,
        int CreatedByUserId,
        ModelTaskStatus Status,
        ModelTaskPriority Priority,
        DateTime? DueDate,
        decimal? EstimatedHours
    );

    public class TaskEndpoints
    {
        public static void MapTaskEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/tasks").WithTags("Tasks");


            group.MapPost("/", async (CreateTaskRequest request, AppDbContext db) =>
            {
                if (string.IsNullOrWhiteSpace(request.Title))
                    return Results.BadRequest(new { message = "Görev başlığı zorunludur." });

                var projectExists = await db.Projects.AnyAsync(p => p.Id == request.ProjectId && !p.IsDeleted);
                if (!projectExists)
                    return Results.BadRequest(new { message = "Geçersiz proje." });

                var creatorExists = await db.Users.AnyAsync(u => u.Id == request.CreatedByUserId && !u.IsDeleted);
                if (!creatorExists)
                    return Results.BadRequest(new { message = "Geçersiz kullanıcı." });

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
                    CreatedByUserId = request.CreatedByUserId,
                    Status = request.Status,
                    Priority = request.Priority,
                    DueDate = request.DueDate.HasValue ? DateTime.SpecifyKind(request.DueDate.Value, DateTimeKind.Utc) : null,
                    EstimatedHours = request.EstimatedHours,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                db.Tasks.Add(task);
                await db.SaveChangesAsync();

                return Results.Created($"/api/tasks/{task.Id}", new
                {
                    task.Id,
                    task.Title,
                    task.ProjectId,
                    Status = task.Status.ToString(),
                    Priority = task.Priority.ToString(),
                    task.CreatedAt
                });
            }).WithName("CreateTask");

            group.MapGet("/", async (AppDbContext db, string? projectId = null, string? status = null, string? priority = null) =>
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

                var items = await query
                    .OrderByDescending(t => t.CreatedAt)
                    .Select(t => new
                    {
                        t.Id,
                        t.Title,
                        t.Description,
                        t.ProjectId,
                        t.AssignedToUserId,
                        t.CreatedByUserId,
                        Status = t.Status.ToString(),
                        Priority = t.Priority.ToString(),
                        t.DueDate,
                        t.EstimatedHours,
                        t.CreatedAt
                    })
                    .ToListAsync();

                return Results.Ok(items);
            }).WithName("GetTasks");

            group.MapPatch("/{id}/status", async (int id, UpdateTaskStatusRequest request, AppDbContext db) =>
            {
                var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
                if (task == null)
                    return Results.NotFound(new { message = "Görev bulunamadı." });

                task.Status = request.Status;
                task.UpdatedAt = DateTime.UtcNow;
                if (request.Status == ModelTaskStatus.Done)
                    task.CompletedAt = DateTime.UtcNow;

                await db.SaveChangesAsync();
                return Results.Ok(new { task.Id, Status = task.Status.ToString(), task.UpdatedAt });
            }).WithName("UpdateTaskStatus");
        }
    }
}

public record UpdateTaskStatusRequest(ModelTaskStatus Status);
