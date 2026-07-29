using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
namespace project_management_system.Endpoints
{
    public record CreateProjectRequest(
        string Name,
        string? Description,
        DateTime StartDate,
        DateTime? EndDate,
        ProjectStatus Status,
        int OwnerId,
        int RequesterId
    );

    public record AddProjectMemberRequest(int UserId,  ProjectMemberRole Role, int RequesterId);
    public record UpdateProjectRequest(int RequesterId, string Name, string? Description, DateTime StartDate, DateTime? EndDate, ProjectStatus Status);

    public class ProjectEndpoints
    {
        public static void MapProjectEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/projects").WithTags("Projects");

            group.MapPost("/", async (CreateProjectRequest request, AppDbContext db) =>
            {
                
                var userRole = await db.Users.Where(u => u.Id == request.RequesterId).Select(u => u.Role).FirstOrDefaultAsync();
                
                if (userRole != RoleEnum.Admin && userRole != RoleEnum.ProjectManager)
                {
                    return Results.Forbid();
                }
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

            group.MapGet("/", async (AppDbContext db, int page = 1, int pageSize = 10, string? status = null, int? userId = null) =>
            {
                if (!userId.HasValue) return Results.Forbid();
                var userRole = await db.Users.Where(u => u.Id == userId).Select(u => u.Role).FirstOrDefaultAsync();
                if (userRole != RoleEnum.Admin && userRole != RoleEnum.ProjectManager && userRole != RoleEnum.TeamMember)
                {
                    return Results.Forbid();
                }
                var query = db.Projects
                    .Where(p => !p.IsDeleted)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(status) && Enum.TryParse<ProjectStatus>(status, ignoreCase: true, out var parsedStatus))
                    query = query.Where(p => p.Status == parsedStatus);

                if (userRole !!= RoleEnum.Admin)
                {
                    var memberProjectIds = db.ProjectMembers
                        .Where(m => m.UserId == userId.Value && m.IsActive)
                        .Select(m => m.ProjectId);
                    query = query.Where(p => p.OwnerId == userId.Value || memberProjectIds.Contains(p.Id));
                }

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

            group.MapGet("/{id}", async (int id, int requesterId, AppDbContext db) =>
            {
                var project = await db.Projects
                    .Include(p => p.Owner)
                    .Where(p => p.Id == id && !p.IsDeleted)
                    .FirstOrDefaultAsync();
                if (project == null) return Results.NotFound(new { message = "Project not found." });

                bool canView = await AuthHelper.IsProjectMemberOrOwner(db, id, requesterId)
                               || await AuthHelper.IsAdmin(db, requesterId);
                if (!canView)
                    return Results.Json(new { message = "Access denied. You must be a project member or owner to view this project." }, statusCode: 403);

                return Results.Ok(new
                {
                    project.Id,
                    project.Name,
                    project.Description,
                    project.StartDate,
                    project.EndDate,
                    Status = project.Status.ToString(),
                    project.OwnerId,
                    OwnerName = project.Owner.FirstName + " " + project.Owner.LastName,
                    OwnerEmail = project.Owner.Email,
                    project.IsArchived,
                    project.ArchivedAt,
                    project.CreatedAt,
                    project.UpdatedAt
                });
            }).WithName("GetProjectById");

            group.MapPut("/{id}", async (int id, UpdateProjectRequest req, AppDbContext db) =>
            {
                if (string.IsNullOrWhiteSpace(req.Name))
                    return Results.BadRequest(new { message = "Name is required." });

                var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
                if (project == null)
                    return Results.NotFound(new { message = "Project not found." });

                bool canEdit = await AuthHelper.IsProjectOwnerOrAdmin(db, id, req.RequesterId);
                if (!canEdit)
                    return Results.Json(new { message = "Access denied. Only the project owner or Admin can edit projects." }, statusCode: 403);

                project.Name = req.Name;
                project.Description = req.Description;
                project.StartDate = DateTime.SpecifyKind(req.StartDate, DateTimeKind.Utc);
                project.EndDate = req.EndDate.HasValue ? DateTime.SpecifyKind(req.EndDate.Value, DateTimeKind.Utc) : null;
                project.Status = req.Status;
                project.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();

                return Results.Ok(new { project.Id, project.Name, Status = project.Status.ToString(), project.UpdatedAt });
            }).WithName("UpdateProject");

            group.MapGet("/{id}/members", async (int id, AppDbContext db) =>
            {
                var members = await db.ProjectMembers
                    .Include(m => m.User)
                    .Where(m => m.ProjectId == id && m.IsActive)
                    .Select(m => new
                    {
                        m.Id,
                        m.UserId,
                        UserName = m.User.FirstName + " " + m.User.LastName,
                        UserEmail = m.User.Email,
                        UserDepartment = m.User.Department,
                        Role = m.User.Role.ToString(),
                        ProjectRole = m.Role.ToString(),
                        m.JoinedAt
                    })
                    .ToListAsync();
                return Results.Ok(members);

            }).WithName("GetProjectMembers");

            group.MapGet("/{id}/comments", async (int id, AppDbContext db) =>
            {
                var comments = await db.Comments
                    .Include(c => c.User)
                    .Where(c => c.ProjectId == id && !c.IsDeleted)
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new
                    {
                        c.Id,
                        c.Content,
                        c.UserId,
                        UserName = c.User.FirstName + " " + c.User.LastName,
                        UserEmail = c.User.Email,
                        c.CreatedAt
                    })
                    .ToListAsync();
                return Results.Ok(comments);
            }).WithName("GetProjectComments");

            group.MapPost("/{id}/comments",async (int id, CreateCommentRequest req, AppDbContext db) =>
            {
                if (string.IsNullOrWhiteSpace(req.Content))
                    return Results.BadRequest(new { message = "Comment content is required." });

                var projectExists = await db.Projects.AnyAsync(p => p.Id == id && !p.IsDeleted);
                if (!projectExists) return Results.NotFound(new { message = "Project not found." });

                var userExists = await db.Users.AnyAsync(u => u.Id == req.UserId && !u.IsDeleted);
                if (!userExists) return Results.BadRequest(new { message = "Invalid user." });

                bool authorized = await AuthHelper.IsProjectMemberOrOwner(db, id, req.UserId);
                if (!authorized)
                    return Results.Json(new { message = "Access denied. Must be a project member or owner to comment." }, statusCode: 403);
                bool isViewer = await db.ProjectMembers
    .AnyAsync(m => m.ProjectId == id
               && m.UserId == req.UserId
               && m.IsActive
               && m.Role == ProjectMemberRole.Viewer);

                if (isViewer)
                    return Results.Json(new { message = "Access denied. Viewers are not allowed to comment." }, statusCode: 403);
                var comment = new CommentModel
                {
                    Content = req.Content,
                    ProjectId = id,
                    UserId = req.UserId,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };
                db.Comments.Add(comment);
                await db.SaveChangesAsync();
                return Results.Created($"/api/projects/{id}/comments/{comment.Id}",
                    new { comment.Id, comment.Content, comment.CreatedAt });
            }).WithName("CreateProjectComment");

            group.MapPost("/{projectId}/members", async (int projectId, AddProjectMemberRequest request, AppDbContext db) =>
            {
                bool canManage = await AuthHelper.IsProjectOwnerOrAdmin(db, projectId, request.RequesterId);
                if (!canManage)
                    return Results.Json(new { message = "Access denied. Only the project owner or Admin can add members." }, statusCode: 403);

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

            group.MapDelete("/{projectId}/members/{memberId}", async (int projectId, int memberId, int requesterId, AppDbContext db) =>
            {
                bool canManage = await AuthHelper.IsProjectOwnerOrAdmin(db, projectId, requesterId);
                if (!canManage)
                    return Results.Json(new { message = "Access denied. Only the project owner or Admin can remove members." }, statusCode: 403);

                var member = await db.ProjectMembers
                    .FirstOrDefaultAsync(m => m.Id == memberId && m.ProjectId == projectId && m.IsActive);
                if (member == null)
                    return Results.NotFound(new { message = "Member not found." });

                member.IsActive = false;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Member removed." });
            }).WithName("RemoveProjectMember");

            group.MapDelete("/{id}", async (int id, int requesterId, AppDbContext db) =>
            {
                var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
                if (project == null)
                    return Results.NotFound(new { message = "Project not found." });

                bool canDelete = await AuthHelper.IsProjectOwnerOrAdmin(db, id, requesterId);
                if (!canDelete)
                    return Results.Json(new { message = "Access denied. Only the project owner or Admin can delete projects." }, statusCode: 403);

                project.IsDeleted = true;
                project.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return Results.Ok(new { message = "Project deleted." });
            }).WithName("DeleteProject");
        }
    }
}
