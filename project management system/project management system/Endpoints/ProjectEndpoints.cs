using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;

namespace project_management_system.Endpoints
{
    public record CreateProjectRequest(
        string Name,
        string? Description,
        DateTime StartDate,
        DateTime? EndDate,
        ProjectStatus Status,
        int OwnerId
    );

    public record AddProjectMemberRequest(int UserId, ProjectMemberRole Role);

    public class ProjectEndpoints
    {
        public static void MapProjectEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/projects").WithTags("Projects");

            group.MapPost("/", async (CreateProjectRequest request, AppDbContext db) =>
            {
                if (string.IsNullOrWhiteSpace(request.Name))
                    return Results.BadRequest(new { message = "Proje adı zorunludur." });

                var ownerExists = await db.Users.AnyAsync(u => u.Id == request.OwnerId && !u.IsDeleted);
                if (!ownerExists)
                    return Results.BadRequest(new { message = "Geçersiz kullanıcı." });

                var project = new ProjectModel
                {
                    Name = request.Name,
                    Description = request.Description,
                    StartDate = DateTime.SpecifyKind(request.StartDate, DateTimeKind.Utc),
                    EndDate = request.EndDate.HasValue ? DateTime.SpecifyKind(request.EndDate.Value, DateTimeKind.Utc) : null,
                    Status = request.Status,
                    OwnerId = request.OwnerId,
                    CreatedAt = DateTime.UtcNow,
                    IsArchived = false,
                    IsDeleted = false
                };

                db.Projects.Add(project);
                await db.SaveChangesAsync();

                return Results.Created($"/api/projects/{project.Id}", new { project.Id, project.Name, project.Status, project.CreatedAt });
            }).WithName("CreateProject");

            group.MapGet("/", async (AppDbContext db, int page = 1, int pageSize = 10, string? status = null) =>
            {
                var query = db.Projects
                    .Where(p => !p.IsDeleted)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(status) && Enum.TryParse<ProjectStatus>(status, ignoreCase: true, out var parsedStatus))
                    query = query.Where(p => p.Status == parsedStatus);

                var total = await query.CountAsync();

                var items = await query
                    .OrderByDescending(p => p.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(p => new
                    {
                        p.Id,
                        p.Name,
                        p.Description,
                        p.StartDate,
                        p.EndDate,
                        Status = p.Status.ToString(),
                        p.OwnerId,
                        p.IsArchived,
                        p.CreatedAt
                    })
                    .ToListAsync();

                return Results.Ok(new { items, totalCount = total, page, pageSize });
            }).WithName("GetProjects");

            group.MapPost("/{projectId}/members", async (int projectId, AddProjectMemberRequest request, AppDbContext db) =>
            {
                var projectExists = await db.Projects.AnyAsync(p => p.Id == projectId && !p.IsDeleted);
                if (!projectExists)
                    return Results.NotFound(new { message = "Proje bulunamadı." });

                var userExists = await db.Users.AnyAsync(u => u.Id == request.UserId && !u.IsDeleted);
                if (!userExists)
                    return Results.BadRequest(new { message = "Geçersiz kullanıcı." });

                var alreadyMember = await db.ProjectMembers
                    .AnyAsync(m => m.ProjectId == projectId && m.UserId == request.UserId && m.IsActive);
                if (alreadyMember)
                    return Results.BadRequest(new { message = "Kullanıcı zaten bu projenin üyesi." });

                var member = new ProjectMemberModel
                {
                    ProjectId = projectId,
                    UserId = request.UserId,
                    Role = request.Role,
                    JoinedAt = DateTime.UtcNow,
                    IsActive = true
                };

                db.ProjectMembers.Add(member);
                await db.SaveChangesAsync();

                return Results.Created($"/api/projects/{projectId}/members/{member.Id}",
                    new { member.Id, member.ProjectId, member.UserId, Role = member.Role.ToString(), member.JoinedAt });
            }).WithName("AddProjectMember");
        }
    }
}
