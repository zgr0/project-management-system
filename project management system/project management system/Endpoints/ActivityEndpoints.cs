using Microsoft.EntityFrameworkCore;
using project_management_system.Data;

namespace project_management_system.Endpoints
{
    public class ActivityEndpoints
    {
        public static void MapActivityEndpoints(WebApplication app)
        {
            app.MapGet("/api/activity", async (AppDbContext db, int limit = 10, int? taskId = null) =>
            {
                var commentsQ = db.Comments
                    .Include(c => c.User)
                    .Include(c => c.Task)
                    .Include(c => c.Project)
                    .Where(c => !c.IsDeleted);
                if (taskId.HasValue)
                    commentsQ = commentsQ.Where(c => c.TaskId == taskId.Value);

                var comments = await commentsQ
                    .OrderByDescending(c => c.CreatedAt)
                    .Take(limit)
                    .Select(c => new
                    {
                        type      = "comment",
                        message   = c.Content,
                        userName  = c.User.FirstName + " " + c.User.LastName,
                        context   = c.Task != null ? "Task: " + c.Task.Title
                                  : c.Project != null ? "Project: " + c.Project.Name
                                  : "",
                        linkType  = c.TaskId != null ? "task" : "project",
                        linkId    = c.TaskId ?? c.ProjectId,
                        createdAt = c.CreatedAt
                    })
                    .ToListAsync();

                var historiesQ = db.TaskHistories
                    .Include(h => h.ChangedByUser)
                    .Include(h => h.Task)
                    .AsQueryable();
                if (taskId.HasValue)
                    historiesQ = historiesQ.Where(h => h.TaskId == taskId.Value);

                var histories = await historiesQ
                    .OrderByDescending(h => h.CreatedAt)
                    .Take(limit)
                    .Select(h => new
                    {
                        type      = "history",
                        message   = h.OldValue != null
                                    ? $"Status: {h.OldValue} → {h.NewValue}"
                                    : h.Description ?? "Updated",
                        userName  = h.ChangedByUser.FirstName + " " + h.ChangedByUser.LastName,
                        context   = "Task: " + h.Task.Title,
                        linkType  = "task",
                        linkId    = (int?)h.TaskId,
                        createdAt = h.CreatedAt
                    })
                    .ToListAsync();

                var feed = comments.Cast<object>()
                    .Concat(histories.Cast<object>())
                    .OrderByDescending(x => (DateTime)x.GetType().GetProperty("createdAt")!.GetValue(x)!)
                    .Take(limit)
                    .ToList();

                return Results.Ok(feed);
            }).RequireAuthorization().WithTags("Activity").WithName("GetActivity");
        }
    }
}
