using Microsoft.EntityFrameworkCore;
using project_management_system.Data;
using project_management_system.Models;
using project_management_system.DTOs.Requests.Project;
using project_management_system.DTOs.Requests.Task;
using project_management_system.DTOs.Responses.Project;
using project_management_system.DTOs.Responses.Comment;
using project_management_system.Services;
using System.Security.Claims;

namespace project_management_system.Endpoints
{
    public class ProjectEndpoints
    {
        public static void MapProjectEndpoints(WebApplication app)
        {
            var group = app.MapGroup("/api/projects").WithTags("Projects").RequireAuthorization();

            group.MapPost("/", async (CreateProjectRequest request, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var userRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();

                if (userRole != RoleEnum.Admin && userRole != RoleEnum.ProjectManager)
                    return Results.Forbid();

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

            group.MapGet("/", async (ClaimsPrincipal claimUser, AppDbContext db, int page = 1, int pageSize = 10, string? status = null, string? name = null) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var userRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (userRole != RoleEnum.Admin && userRole != RoleEnum.ProjectManager && userRole != RoleEnum.TeamMember && userRole != RoleEnum.Viewer)
                    return Results.Forbid();

                var query = db.Projects
                    .Where(p => !p.IsDeleted)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(status) && Enum.TryParse<ProjectStatus>(status, ignoreCase: true, out var parsedStatus))
                    query = query.Where(p => p.Status == parsedStatus);

                if (!string.IsNullOrEmpty(name))
                    query = query.Where(p => EF.Functions.ILike(p.Name, $"%{name}%"));

                if (userRole != RoleEnum.Admin)
                {
                    var memberProjectIds = db.ProjectMembers
                        .Where(m => m.UserId == callerId && m.IsActive)
                        .Select(m => m.ProjectId);
                    query = query.Where(p => p.OwnerId == callerId || memberProjectIds.Contains(p.Id));
                }

                var total = await query.CountAsync();
                var items = await query
                    .OrderByDescending(p => p.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(p => new ProjectResponse(p.Id, p.Name, p.Description, p.StartDate, p.EndDate, p.Status.ToString(), p.OwnerId, p.IsArchived, p.CreatedAt))
                    .ToListAsync();

                return Results.Ok(new { items, totalCount = total, page, pageSize });
            }).WithName("GetProjects");

            group.MapGet("/{id}", async (int id, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var project = await db.Projects
                    .Include(p => p.Owner)
                    .Where(p => p.Id == id && !p.IsDeleted)
                    .FirstOrDefaultAsync();
                if (project == null) return Results.NotFound(new { message = "Project not found." });

                bool canView = await AuthHelper.IsProjectMemberOrOwner(db, id, callerId)
                               || await AuthHelper.IsAdmin(db, callerId);
                if (!canView)
                    return Results.Json(new { message = "Access denied. You must be a project member or owner to view this project." }, statusCode: 403);

                return Results.Ok(new ProjectDetailResponse(
                    project.Id, project.Name, project.Description, project.StartDate, project.EndDate,
                    project.Status.ToString(), project.OwnerId,
                    project.Owner.FirstName + " " + project.Owner.LastName,
                    project.Owner.Email, project.IsArchived, project.ArchivedAt,
                    project.CreatedAt, project.UpdatedAt
                ));
            }).WithName("GetProjectById");

            group.MapPut("/{id}", async (int id, UpdateProjectRequest req, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (string.IsNullOrWhiteSpace(req.Name))
                    return Results.BadRequest(new { message = "Name is required." });

                var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
                if (project == null)
                    return Results.NotFound(new { message = "Project not found." });

                bool canEdit = await AuthHelper.IsProjectOwnerOrAdmin(db, id, callerId);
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
                    .Select(m => new ProjectMemberResponse(
                        m.Id, m.UserId, m.User.FirstName + " " + m.User.LastName,
                        m.User.Email, m.User.Department, m.User.Role.ToString(),
                        m.Role.ToString(), m.JoinedAt))
                    .ToListAsync();
                return Results.Ok(members);
            }).WithName("GetProjectMembers");

            group.MapGet("/{id}/comments", async (int id, AppDbContext db) =>
            {
                var comments = await db.Comments
                    .Include(c => c.User)
                    .Where(c => c.ProjectId == id && !c.IsDeleted)
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new CommentResponse(c.Id, c.Content, c.UserId, c.User.FirstName + " " + c.User.LastName, c.User.Email, c.CreatedAt))
                    .ToListAsync();
                return Results.Ok(comments);
            }).WithName("GetProjectComments");

            group.MapPost("/{id}/comments", async (int id, CreateCommentRequest req, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                if (string.IsNullOrWhiteSpace(req.Content))
                    return Results.BadRequest(new { message = "Comment content is required." });

                var projectExists = await db.Projects.AnyAsync(p => p.Id == id && !p.IsDeleted);
                if (!projectExists) return Results.NotFound(new { message = "Project not found." });

                bool authorized = await AuthHelper.IsProjectMemberOrOwner(db, id, callerId);
                if (!authorized)
                    return Results.Json(new { message = "Access denied. Must be a project member or owner to comment." }, statusCode: 403);

                var callerRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (callerRole == RoleEnum.Viewer)
                    return Results.Json(new { message = "Access denied. Viewers are not allowed to comment." }, statusCode: 403);

                var comment = new CommentModel
                {
                    Content = req.Content,
                    ProjectId = id,
                    UserId = callerId,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };
                db.Comments.Add(comment);
                await db.SaveChangesAsync();
                return Results.Created($"/api/projects/{id}/comments/{comment.Id}",
                    new { comment.Id, comment.Content, comment.CreatedAt });
            }).WithName("CreateProjectComment");

            group.MapGet("/{id}/attachments", async (int id, AppDbContext db) =>
                await AttachmentEndpoints.ListAsync(db, taskId: null, projectId: id))
                .WithName("GetProjectAttachments");

            group.MapPost("/{id}/attachments", async (int id, IFormFile? file, ClaimsPrincipal claimUser, AppDbContext db, IFileStorageService storage) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);

                var projectExists = await db.Projects.AnyAsync(p => p.Id == id && !p.IsDeleted);
                if (!projectExists) return Results.NotFound(new { message = "Project not found." });

                bool authorized = await AuthHelper.IsProjectMemberOrOwner(db, id, callerId);
                if (!authorized)
                    return Results.Json(new { message = "Access denied. Must be a project member or owner to upload files." }, statusCode: 403);

                var callerRole = await db.Users.Where(u => u.Id == callerId).Select(u => u.Role).FirstOrDefaultAsync();
                if (callerRole == RoleEnum.Viewer)
                    return Results.Json(new { message = "Access denied. Viewers are not allowed to upload files." }, statusCode: 403);

                return await AttachmentEndpoints.UploadAsync(db, storage, file, callerId, taskId: null, projectId: id,
                    createdLocationPrefix: "/api/attachments");
            }).DisableAntiforgery()
              .WithMetadata(new Microsoft.AspNetCore.Mvc.DisableRequestSizeLimitAttribute())
              .WithName("CreateProjectAttachment");

            group.MapPost("/{projectId}/members", async (int projectId, AddProjectMemberRequest request, ClaimsPrincipal claimUser, AppDbContext db, IEmailNotificationService emailService) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                bool canManage = await AuthHelper.IsProjectOwnerOrAdmin(db, projectId, callerId);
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

                await emailService.NotifyAddedToProjectAsync(projectId, request.UserId);

                return Results.Created($"/api/projects/{projectId}/members/{member.Id}",
                    new { member.Id, member.ProjectId, member.UserId, Role = member.Role.ToString(), member.JoinedAt });
            }).WithName("AddProjectMember");

            group.MapDelete("/{projectId}/members/{memberId}", async (int projectId, int memberId, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                bool canManage = await AuthHelper.IsProjectOwnerOrAdmin(db, projectId, callerId);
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

            group.MapDelete("/{id}", async (int id, ClaimsPrincipal claimUser, AppDbContext db) =>
            {
                var callerId = int.Parse(claimUser.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
                if (project == null)
                    return Results.NotFound(new { message = "Project not found." });

                bool canDelete = await AuthHelper.IsProjectOwnerOrAdmin(db, id, callerId);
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
